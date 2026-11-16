using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal struct OdsSettings
    {
        public Color RingColor;
        public Color HeadingColor;
        public Color MissileColor;
        public Color AlertColor;
        public Color BorderColor;
        public float Opacity;
        public float IdleDim;
        public float BackgroundOpacity;
        public float LineThickness;
        public float FontScale;
        public float CornerRadius;
        public float RangeKm;
        public bool ShowLabel;
        public bool ShowHeading;
        public bool ShowRingLabels;
        public bool ShowMissileLines;
        public bool ShowOwnShip;
        public bool ShowRangeLabels;
        public bool ShowNotch;
        public int MaxContacts;
        public bool AlertFlash;
        public float AlertFlashRate;
    }

    internal sealed class OnboardDefenseRenderer : IDisposable
    {
        private readonly Action<string> _log;
        private readonly PodHudFont _font = new PodHudFont();
        private readonly List<Missile> _missiles = new List<Missile>();
        private bool _fontLoadRequested;
        private Texture2D _panelFill;
        private Texture2D _panelBorder;
        private const int PanelTextureSize = 512;
        private int _panelWidth;
        private int _panelHeight;
        private float _panelCornerRadius = -1f;

        public bool LastVisible { get; private set; }
        public bool LastAlert { get; private set; }
        public int LastContactCount { get; private set; }
        public int LastNotchCount { get; private set; }
        public float LastHeading { get; private set; }
        public float LastRangeKm { get; private set; }
        public float LastNearestRange { get; private set; }
        public Rect LastRect { get; private set; }

        public OnboardDefenseRenderer(Action<string> log)
        {
            _log = log;
        }

        public void Dispose()
        {
            _font.Dispose();
            DestroyPanelTexture(ref _panelFill);
            DestroyPanelTexture(ref _panelBorder);
        }

        public void Draw(
            Rect rect,
            Aircraft aircraft,
            MissileWarning warning,
            OdsSettings settings,
            IReadOnlyList<OdsNotchCue> notches = null)
        {
            LastVisible = false;
            LastAlert = false;
            LastContactCount = 0;
            LastNotchCount = 0;
            LastNearestRange = 0f;
            LastRect = rect;
            LastRangeKm = Mathf.Max(2f, settings.RangeKm);

            if (rect.width < 40f ||
                rect.height < 40f ||
                aircraft == null)
            {
                return;
            }

            if (Event.current != null &&
                Event.current.type != EventType.Repaint)
            {
                return;
            }

            EnsureFont();
            LastVisible = true;
            LastHeading = Heading(aircraft);

            bool alert = warning != null && warning.IsWarning();
            List<Missile> missiles = CollectMissiles(warning, ref alert);
            LastAlert = alert;
            LastContactCount = missiles.Count;

            float opacity = Mathf.Clamp01(settings.Opacity) *
                            (alert
                                ? 1f
                                : Mathf.Clamp01(settings.IdleDim));
            if (alert &&
                settings.AlertFlash &&
                Mathf.Repeat(
                    Time.unscaledTime *
                    Mathf.Max(0.1f, settings.AlertFlashRate),
                    1f) < 0.5f)
            {
                opacity *= 0.58f;
            }

            if (opacity <= 0.001f)
            {
                return;
            }

            Color ring = alert
                ? settings.AlertColor
                : settings.RingColor;
            Color headingColor = alert
                ? settings.AlertColor
                : settings.HeadingColor;
            Color missileColor = alert
                ? Color.Lerp(settings.MissileColor, Color.white, 0.22f)
                : settings.MissileColor;
            Color border = alert
                ? settings.AlertColor
                : settings.BorderColor;
            ring.a *= opacity;
            headingColor.a *= opacity;
            missileColor.a *= opacity;
            border.a *= opacity;
            Color label = alert
                ? Dim(ring, 0.95f)
                : Dim(ring, 0.88f);

            int width = Mathf.Max(40, Mathf.RoundToInt(rect.width));
            int height = Mathf.Max(40, Mathf.RoundToInt(rect.height));
            float thickness = Mathf.Max(0.75f, settings.LineThickness);
            float rangeKm = Mathf.Max(2f, settings.RangeKm);
            float halfRangeMeters = rangeKm * 500f;

            GUI.depth = -902;
            Color previous = GUI.color;
            GUI.BeginGroup(rect);
            try
            {
                EnsurePanelTextures(
                    width,
                    height,
                    settings.CornerRadius);
                if (_panelFill != null)
                {
                    Color fill = new Color(
                        0.008f,
                        0.022f,
                        0.014f,
                        Mathf.Clamp01(settings.BackgroundOpacity) *
                        opacity);
                    GUI.color = fill;
                    GUI.DrawTexture(
                        new Rect(0f, 0f, width, height),
                        _panelFill,
                        ScaleMode.StretchToFill,
                        true);
                }

                if (_panelBorder != null)
                {
                    GUI.color = border;
                    GUI.DrawTexture(
                        new Rect(0f, 0f, width, height),
                        _panelBorder,
                        ScaleMode.StretchToFill,
                        true);
                }
                GUI.color = Color.white;

                float margin = Mathf.Clamp(
                    Mathf.Min(width, height) * 0.035f,
                    5f,
                    18f);
                float labelSize = Mathf.Clamp(
                    height * 0.055f,
                    10f,
                    22f) * Mathf.Max(0.5f, settings.FontScale);
                if (settings.ShowLabel)
                {
                    _font.Draw(
                        "ODS",
                        margin,
                        margin,
                        labelSize,
                        label,
                        true);
                }

                if (settings.ShowHeading)
                {
                    DrawHeadingBox(
                        width,
                        height,
                        margin,
                        labelSize,
                        headingColor,
                        opacity);
                }

                float topReserve = settings.ShowHeading
                    ? height * 0.17f
                    : height * 0.08f;
                float bottomReserve = height * 0.055f;
                float diameter = Mathf.Min(
                    width * 0.72f,
                    height - topReserve - bottomReserve);
                diameter = Mathf.Max(24f, diameter);
                float radius = diameter * 0.5f;
                Vector2 center = new Vector2(
                    width * 0.5f,
                    topReserve + radius + height * 0.015f);
                float innerRadius = radius * 0.5f;

                DrawCircle(
                    center,
                    radius,
                    56,
                    thickness,
                    ring);
                DrawCircle(
                    center,
                    innerRadius,
                    36,
                    Mathf.Max(0.75f, thickness * 0.8f),
                    Dim(ring, 0.72f));

                DrawRoseLines(
                    center,
                    radius,
                    thickness,
                    Dim(ring, 0.62f));

                DrawTicks(
                    center,
                    radius,
                    thickness,
                    ring);
                if (settings.ShowRingLabels)
                {
                    DrawRingLabels(
                        center,
                        radius,
                        labelSize,
                        Dim(ring, 0.9f));
                }

                if (settings.ShowOwnShip)
                {
                    DrawOwnShip(
                        center,
                        Mathf.Clamp(
                            Mathf.Min(width, height) * 0.042f,
                            5f,
                            14f),
                        Mathf.Max(1f, thickness),
                        Dim(ring, 0.95f));
                }

                float contactSize = Mathf.Clamp(
                    Mathf.Min(width, height) * 0.027f,
                    3.5f,
                    10f);
                int maxContacts = Mathf.Clamp(settings.MaxContacts, 1, 16);
                int drawn = 0;
                float nearest = float.PositiveInfinity;
                for (int i = 0; i < missiles.Count && drawn < maxContacts; i++)
                {
                    Missile missile = missiles[i];
                    if (missile == null ||
                        missile.disabled ||
                        !missile.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    Vector3 delta = missile.transform.position -
                                    aircraft.transform.position;
                    float distance = delta.magnitude;
                    if (distance < 0.01f)
                    {
                        continue;
                    }

                    nearest = Mathf.Min(nearest, distance);
                    float bearing = Mathf.Repeat(
                        Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg,
                        360f);
                    float normalized = Mathf.Clamp01(
                        distance / Mathf.Max(1f, halfRangeMeters));
                    Vector2 point = PointOnRose(
                        center,
                        Mathf.Max(
                            radius * 0.035f,
                            radius * normalized),
                        bearing);
                    bool beyond = distance > halfRangeMeters;

                    if (settings.ShowMissileLines)
                    {
                        DrawLine(
                            center,
                            point,
                            Mathf.Max(1f, thickness * 1.15f),
                            Dim(missileColor, 0.82f));
                    }

                    DrawDiamond(
                        point,
                        contactSize,
                        2f,
                        missileColor);
                    DrawCircle(
                        point,
                        Mathf.Max(1f, contactSize * 0.28f),
                        10,
                        1f,
                        missileColor);
                    if (beyond)
                    {
                        DrawInboundChevron(
                            point,
                            center,
                            contactSize,
                            missileColor);
                    }
                }

                if (float.IsPositiveInfinity(nearest))
                {
                    LastNearestRange = 0f;
                }
                else
                {
                    LastNearestRange = nearest;
                }

                if (settings.ShowNotch && notches != null)
                {
                    for (int i = 0; i < notches.Count; i++)
                    {
                        Vector3 direction = notches[i].Direction;
                        direction.y = 0f;
                        if (direction.sqrMagnitude < 1f)
                        {
                            continue;
                        }

                        float bearing = Mathf.Repeat(
                            Mathf.Atan2(direction.x, direction.z) *
                            Mathf.Rad2Deg,
                            360f);
                        Vector2 inner = PointOnRose(
                            center,
                            radius * 0.84f,
                            bearing);
                        Vector2 outer = PointOnRose(
                            center,
                            radius * 0.98f,
                            bearing);
                        Color notchColor = notches[i].Color;
                        notchColor.a *= opacity;
                        DrawLine(
                            inner,
                            outer,
                            Mathf.Max(1f, thickness * 1.8f),
                            notchColor);
                        DrawDiamond(
                            outer,
                            contactSize * 0.82f,
                            2f,
                            notchColor);
                        LastNotchCount++;
                    }
                }

                DrawCircle(
                    center,
                    Mathf.Max(1.2f, thickness),
                    12,
                    1f,
                    Dim(ring, 0.85f));

                if (settings.ShowRangeLabels)
                {
                    string rangeText = (rangeKm * 0.5f).ToString("0.#") + " km";
                    float rangeFont = Mathf.Max(8f, labelSize * 0.72f);
                    float rangeWidth = _font.Measure(
                        rangeText,
                        rangeFont,
                        true);
                    _font.Draw(
                        rangeText,
                        width - margin - rangeWidth,
                        height - margin - rangeFont,
                        rangeFont,
                        Dim(ring, 0.72f),
                        true);
                }
            }
            finally
            {
                GUI.EndGroup();
                GUI.color = previous;
            }
        }

        private void DrawHeadingBox(
            float width,
            float height,
            float margin,
            float fontSize,
            Color color,
            float opacity)
        {
            float boxWidth = Mathf.Max(fontSize * 3.1f, 34f);
            float boxHeight = Mathf.Max(fontSize * 1.35f, 15f);
            Rect box = new Rect(
                width * 0.5f - boxWidth * 0.5f,
                margin * 0.9f,
                boxWidth,
                boxHeight);
            FillRect(
                new Rect(box.x, box.y, box.width, box.height),
                new Color(color.r, color.g, color.b, 0.16f * opacity));
            DrawBorder(box, color, 1.2f);
            TextCentered(
                Mathf.RoundToInt(LastHeading)
                    .ToString("000"),
                new Vector2(box.center.x, box.center.y),
                fontSize * 0.82f,
                color);
        }

        private void DrawRoseLines(
            Vector2 center,
            float radius,
            float thickness,
            Color color)
        {
            for (int i = 0; i < 4; i++)
            {
                float bearing = i * 90f;
                DrawLine(
                    center,
                    PointOnRose(center, radius, bearing),
                    Mathf.Max(0.75f, thickness * 0.8f),
                    color);
            }
        }

        private void DrawTicks(
            Vector2 center,
            float radius,
            float thickness,
            Color color)
        {
            for (int degrees = 0; degrees < 360; degrees += 5)
            {
                float length = degrees % 30 == 0
                    ? radius * 0.075f
                    : radius * 0.035f;
                Vector2 inner = PointOnRose(center, radius, degrees);
                Vector2 outer = PointOnRose(
                    center,
                    radius + length,
                    degrees);
                DrawLine(
                    inner,
                    outer,
                    Mathf.Max(0.75f, thickness * 0.75f),
                    color);
            }
        }

        private void DrawRingLabels(
            Vector2 center,
            float radius,
            float fontSize,
            Color color)
        {
            for (int degrees = 0; degrees < 360; degrees += 30)
            {
                string label = degrees == 0
                    ? "0"
                    : degrees.ToString("0");
                Vector2 point = PointOnRose(
                    center,
                    radius + fontSize * 1.35f,
                    degrees);
                TextCentered(
                    label,
                    point,
                    fontSize * 0.78f,
                    color);
            }
        }

        private void DrawOwnShip(
            Vector2 center,
            float size,
            float thickness,
            Color color)
        {
            Vector2 heading = new Vector2(
                Mathf.Sin(LastHeading * Mathf.Deg2Rad),
                -Mathf.Cos(LastHeading * Mathf.Deg2Rad));
            Vector2 side = new Vector2(-heading.y, heading.x);
            Vector2 tip = center + heading * size;
            Vector2 left = center - heading * size * 0.55f + side * size * 0.55f;
            Vector2 right = center - heading * size * 0.55f - side * size * 0.55f;
            DrawLine(tip, left, thickness, color);
            DrawLine(tip, right, thickness, color);
            DrawLine(left, right, thickness, color);
        }

        private void DrawInboundChevron(
            Vector2 point,
            Vector2 center,
            float size,
            Color color)
        {
            Vector2 direction = (center - point).normalized;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector2.up;
            }

            Vector2 side = new Vector2(-direction.y, direction.x);
            Vector2 tip = point - direction * size * 1.5f;
            Vector2 left = point + side * size;
            Vector2 right = point - side * size;
            DrawLine(left, tip, 1.5f, color);
            DrawLine(right, tip, 1.5f, color);
        }

        private List<Missile> CollectMissiles(
            MissileWarning warning,
            ref bool alert)
        {
            List<Missile> result = _missiles;
            result.Clear();
            if (warning == null)
            {
                return result;
            }

            List<Missile> known = warning.knownMissiles;
            if (known != null)
            {
                for (int i = 0; i < known.Count; i++)
                {
                    Missile missile = known[i];
                    if (missile != null &&
                        !missile.disabled &&
                        missile.gameObject.activeInHierarchy)
                    {
                        result.Add(missile);
                    }
                }
            }

            if (result.Count == 0 &&
                warning.TryGetNearestIncoming(out Missile nearest) &&
                nearest != null &&
                !nearest.disabled &&
                nearest.gameObject.activeInHierarchy)
            {
                result.Add(nearest);
            }

            if (result.Count > 0)
            {
                alert = true;
            }

            return result;
        }

        private static float Heading(Aircraft aircraft)
        {
            Vector3 forward = aircraft.transform.forward;
            return Mathf.Repeat(
                Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg,
                360f);
        }

        private static Vector2 PointOnRose(
            Vector2 center,
            float radius,
            float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return center + new Vector2(
                Mathf.Sin(radians),
                -Mathf.Cos(radians)) * radius;
        }

        private void EnsureFont()
        {
            if (_fontLoadRequested)
            {
                return;
            }

            _fontLoadRequested = true;
            _font.EnsureLoaded(_log);
        }

        private void EnsurePanelTextures(
            int width,
            int height,
            float cornerFraction)
        {
            // The panel is attached to the HMD window, so its pixel size
            // changes on every cockpit-FOV step while the mouse wheel is
            // scrolling. Rebuilding these per-pixel textures at each new
            // size caused 30-60 ms hitches. Build them once at a fixed
            // resolution and let IMGUI stretch them to the current rect.
            if (_panelFill != null &&
                _panelWidth == PanelTextureSize &&
                _panelHeight == PanelTextureSize &&
                Mathf.Abs(_panelCornerRadius - cornerFraction) < 0.0001f)
            {
                return;
            }

            DestroyPanelTexture(ref _panelFill);
            DestroyPanelTexture(ref _panelBorder);
            _panelWidth = PanelTextureSize;
            _panelHeight = PanelTextureSize;
            _panelCornerRadius = cornerFraction;

            const int textureWidth = PanelTextureSize;
            const int textureHeight = PanelTextureSize;
            float min = Mathf.Min(textureWidth, textureHeight);
            float baseRadius = Mathf.Clamp(
                cornerFraction * min,
                2f,
                min * 0.22f);
            float leftRadius = baseRadius;
            float topRight = Mathf.Max(1.5f, baseRadius * 0.18f);
            float bottomRight = Mathf.Max(baseRadius, min * 0.16f);
            float border = Mathf.Clamp(
                Mathf.Max(1.25f, min * 0.008f),
                1f,
                3f);

            Color32[] fillPixels =
                new Color32[textureWidth * textureHeight];
            Color32[] borderPixels =
                new Color32[textureWidth * textureHeight];
            for (int y = 0; y < textureHeight; y++)
            {
                for (int x = 0; x < textureWidth; x++)
                {
                    float outer = Coverage(
                        x,
                        y,
                        textureWidth,
                        textureHeight,
                        leftRadius,
                        topRight,
                        leftRadius,
                        bottomRight);
                    float inner = Coverage(
                        x + border,
                        y + border,
                        textureWidth - border * 2f,
                        textureHeight - border * 2f,
                        Mathf.Max(1f, leftRadius - border),
                        Mathf.Max(1f, topRight - border),
                        Mathf.Max(1f, leftRadius - border),
                        Mathf.Max(1f, bottomRight - border));
                    int index = y * textureWidth + x;
                    byte fillAlpha = (byte)Mathf.RoundToInt(
                        Mathf.Clamp01(outer) * 255f);
                    byte borderAlpha = (byte)Mathf.RoundToInt(
                        Mathf.Clamp01(outer - inner) * 255f);
                    fillPixels[index] = new Color32(255, 255, 255, fillAlpha);
                    borderPixels[index] = new Color32(255, 255, 255, borderAlpha);
                }
            }

            _panelFill = new Texture2D(
                textureWidth,
                textureHeight,
                TextureFormat.RGBA32,
                false)
            {
                name = "NucopOdsFill",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            _panelFill.SetPixels32(fillPixels);
            _panelFill.Apply(false, false);

            _panelBorder = new Texture2D(
                textureWidth,
                textureHeight,
                TextureFormat.RGBA32,
                false)
            {
                name = "NucopOdsBorder",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            _panelBorder.SetPixels32(borderPixels);
            _panelBorder.Apply(false, false);
        }

        private static float Coverage(
            float x,
            float y,
            float width,
            float height,
            float leftRadius,
            float topRight,
            float bottomLeft,
            float bottomRight)
        {
            if (width <= 1f || height <= 1f)
            {
                return 0f;
            }

            // 2x2 supersampling gives smooth corners without a huge texture.
            float total = 0f;
            for (int sy = 0; sy < 2; sy++)
            {
                for (int sx = 0; sx < 2; sx++)
                {
                    float px = x + (sx + 0.5f) * 0.5f;
                    float py = y + (sy + 0.5f) * 0.5f;
                    if (InsideRoundedRect(
                            px,
                            py,
                            width,
                            height,
                            leftRadius,
                            topRight,
                            bottomLeft,
                            bottomRight))
                    {
                        total += 0.25f;
                    }
                }
            }

            return total;
        }

        private static bool InsideRoundedRect(
            float x,
            float y,
            float width,
            float height,
            float leftRadius,
            float topRight,
            float bottomLeft,
            float bottomRight)
        {
            if (x < 0f || y < 0f || x > width || y > height)
            {
                return false;
            }

            if (x < leftRadius && y < leftRadius)
            {
                float dx = leftRadius - x;
                float dy = leftRadius - y;
                return dx * dx + dy * dy <= leftRadius * leftRadius;
            }

            if (x > width - topRight && y < topRight)
            {
                float dx = x - (width - topRight);
                float dy = topRight - y;
                return dx * dx + dy * dy <= topRight * topRight;
            }

            if (x < bottomLeft && y > height - bottomLeft)
            {
                float dx = bottomLeft - x;
                float dy = y - (height - bottomLeft);
                return dx * dx + dy * dy <= bottomLeft * bottomLeft;
            }

            if (x > width - bottomRight && y > height - bottomRight)
            {
                float dx = x - (width - bottomRight);
                float dy = y - (height - bottomRight);
                return dx * dx + dy * dy <= bottomRight * bottomRight;
            }

            return true;
        }

        private void DestroyPanelTexture(ref Texture2D texture)
        {
            if (texture != null)
            {
                UnityEngine.Object.Destroy(texture);
                texture = null;
            }
        }

        private void TextCentered(
            string text,
            Vector2 center,
            float fontSize,
            Color color)
        {
            if (string.IsNullOrEmpty(text) || fontSize <= 0.1f)
            {
                return;
            }

            float width = _font.Measure(text, fontSize, true);
            _font.Draw(
                text,
                center.x - width * 0.5f,
                center.y - fontSize * 0.5f,
                fontSize,
                color,
                true);
        }

        private static Color Dim(Color color, float factor)
        {
            factor = Mathf.Clamp01(factor);
            return new Color(
                color.r * factor,
                color.g * factor,
                color.b * factor,
                color.a * factor);
        }

        private void FillRect(Rect rect, Color color)
        {
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return;
            }

            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void DrawBorder(
            Rect rect,
            Color color,
            float thickness)
        {
            float t = Mathf.Max(1f, thickness);
            FillRect(new Rect(rect.x, rect.y, rect.width, t), color);
            FillRect(
                new Rect(rect.x, rect.yMax - t, rect.width, t),
                color);
            FillRect(new Rect(rect.x, rect.y, t, rect.height), color);
            FillRect(
                new Rect(rect.xMax - t, rect.y, t, rect.height),
                color);
        }

        private void DrawCircle(
            Vector2 center,
            float radius,
            int segments,
            float thickness,
            Color color)
        {
            if (radius <= 0.1f)
            {
                return;
            }

            segments = Mathf.Clamp(segments, 8, 128);
            Vector2 previous = center + new Vector2(radius, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                Vector2 point = center + new Vector2(
                    Mathf.Cos(angle),
                    Mathf.Sin(angle)) * radius;
                DrawLine(previous, point, thickness, color);
                previous = point;
            }
        }

        private void DrawDiamond(
            Vector2 center,
            float radius,
            float thickness,
            Color color)
        {
            Vector2 top = center + new Vector2(0f, -radius);
            Vector2 right = center + new Vector2(radius, 0f);
            Vector2 bottom = center + new Vector2(0f, radius);
            Vector2 left = center + new Vector2(-radius, 0f);
            DrawLine(top, right, thickness, color);
            DrawLine(right, bottom, thickness, color);
            DrawLine(bottom, left, thickness, color);
            DrawLine(left, top, thickness, color);
        }

        private void DrawLine(
            Vector2 start,
            Vector2 end,
            float thickness,
            Color color)
        {
            float dx = end.x - start.x;
            float dy = end.y - start.y;
            float length = Mathf.Sqrt(dx * dx + dy * dy);
            if (length < 0.01f)
            {
                return;
            }

            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            GUI.color = color;
            float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(angle, start);
            GUI.DrawTexture(
                new Rect(
                    start.x,
                    start.y - Mathf.Max(0.75f, thickness) * 0.5f,
                    length,
                    Mathf.Max(0.75f, thickness)),
                Texture2D.whiteTexture);
            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }
    }
}
