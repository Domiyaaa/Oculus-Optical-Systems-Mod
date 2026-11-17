using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal enum ReferenceHudStyle
    {
        Auto = 0,
        Tomcat = 1,
        Viper = 2,
        Hornet = 3,
        Herc = 4,
        Thunder = 5,
        Generic = 6
    }

    internal enum ReferenceHudFontMode
    {
        Auto = 0,
        Smooth = 1,
        Pixelated = 2
    }

    internal enum ReferenceHudDensity
    {
        Information = 0,
        Declutter = 1
    }

    internal sealed class ReferenceHudSettings
    {
        public ReferenceHudStyle Style;
        public bool Pixelated;
        public ReferenceHudDensity Density;
        public float Scale = 1f;
        public float Opacity = 1f;
        public float PixelScale = 1f;
        public Color Color = new Color(0.2f, 1f, 0.35f, 1f);
        public float OffsetX;
        public float OffsetY;
        public bool Imperial;
        public Unit Target;
        public string ModeLabel = "NAV";
        public string Baro = "29.92";
        public CoffinMarkerSettings Markers;
        public IReadOnlyList<HudTargetContact> Contacts;
        public int MaxMarkers = 24;
        public bool ShowGunSight = true;
        public CoffinGunPipSettings GunPip = new CoffinGunPipSettings();
    }

    internal sealed class ReferenceHudStyleProfile
    {
        public ReferenceHudStyle Style;
        public float TapeWidthFraction = 0.54f;
        public bool ShowBankScale = true;
        public bool ShowCompactBank;
        public float BankRadiusFraction = 0.2f;
        public int BankTickStep = 15;
        public bool ShowLadderHooks;
        public bool DashedNegativeRungs;
        public float LadderHalfWidthFraction = 0.15f;
        public int LadderSpan = 20;
        public bool StackSpeedAltitude;
        public float BoxOffsetFraction = 0.285f;
        public bool ShowTopCourseLine;
        public float TextScale = 1f;
    }

    internal sealed class ReferenceHudTargetInfo
    {
        public bool HasTarget;
        public bool HasTtg;
        public string Name = string.Empty;
        public string Type = string.Empty;
        public float Range;
        public float Bearing;
        public float Closure;
        public float Ttg;
        public DateTime Eta;
        public bool IsLocked;
    }

    // Screen-space reference HUD. Anchoring, horizon, and flight path marker
    // follow the base game FlightHud: the cockpit boresight point is projected
    // through CameraStateManager.mainCamera, the pitch ladder rotates with the
    // camera roll, and the FPM is cockpit position plus velocity times 1000.
    internal sealed class ReferenceHudRenderer : IDisposable
    {
        private const float TapeSpanDegrees = 100f;

        private const float MarkerCullMargin = 32f;

        private readonly PodHudFont _font = new PodHudFont();
        private readonly StringBuilder _builder = new StringBuilder(64);
        private readonly List<Rect> _markerLabels = new List<Rect>(32);
        private readonly List<HudTargetContact> _markerCandidates =
            new List<HudTargetContact>(64);
        private readonly List<HudTargetContact> _markerDrawList =
            new List<HudTargetContact>(64);
        private readonly HashSet<int> _markerDrawnIds = new HashSet<int>();
        private readonly HashSet<int> _markerSelectedIds = new HashSet<int>();
        private static Texture2D _lineTexture;
        private bool _fontRequested;

        private bool _stateInitialized;
        private bool _wasVisible;
        private bool _visibleThisFrame;
        private bool _boresightOnScreen;
        private int _lastFrame = -1;
        private int _stateFrame = -1;
        private float _hudX;
        private float _hudY;
        private float _pitch;
        private float _bank;
        private float _heading;
        private float _fieldOfView = 60f;
        private float _fpmX;
        private float _fpmY;
        private bool _fpmVisible;
        private float _displayedAoa;
        private bool _aoaInitialized;
        private float _displayedSpeedMps;
        private float _displayedAltitudeMeters;
        private bool _tapeInitialized;
        private PlayerSettings.UnitSystem _tapeUnitSystem;
        private ReferenceHudTargetInfo _targetInfo =
            new ReferenceHudTargetInfo();

        public void Draw(
            Aircraft aircraft,
            Camera camera,
            ReferenceHudSettings settings)
        {
            if (aircraft == null ||
                settings == null ||
                settings.Opacity <= 0.001f)
            {
                return;
            }

            EnsureFont();
            if (!_font.IsReady)
            {
                return;
            }

            Camera projectCamera = camera != null ? camera : Camera.main;
            if (projectCamera == null)
            {
                return;
            }

            float width = Screen.width;
            float height = Screen.height;
            if (width < 4f || height < 4f)
            {
                return;
            }

            int frame = Time.frameCount;
            if (frame != _lastFrame)
            {
                _lastFrame = frame;
                _visibleThisFrame = UpdateState(
                    aircraft,
                    projectCamera,
                    width,
                    height);
                if (!_visibleThisFrame)
                {
                    _wasVisible = false;
                    return;
                }
            }
            else if (!_visibleThisFrame)
            {
                return;
            }

            if (Event.current != null &&
                Event.current.type != EventType.Repaint)
            {
                return;
            }

            float scale = Mathf.Clamp(settings.Scale, 0.5f, 2f);
            ReferenceHudStyleProfile profile = GetProfile(settings.Style);
            float glyph = Mathf.Clamp(
                height * 0.0175f * profile.TextScale,
                11f,
                30f) * scale;
            bool pixel = settings.Pixelated;
            float pixelGlyph = glyph *
                               Mathf.Clamp(settings.PixelScale, 0.7f, 2f);
            Color color = settings.Color;
            color.a *= settings.Opacity;

            float rawCx = _hudX + settings.OffsetX;
            float rawCy = _hudY + settings.OffsetY;
            float marginX = Mathf.Min(140f, width * 0.1f);
            float marginY = Mathf.Min(120f, height * 0.1f);
            float fixedCx = Mathf.Clamp(
                rawCx,
                marginX,
                width - marginX);
            float fixedCy = Mathf.Clamp(
                rawCy,
                marginY,
                height - marginY);
            float pitch = _pitch;
            float bank = _bank;
            float heading = NormalizeHeading(_heading);
            float fov = Mathf.Clamp(_fieldOfView, 15f, 120f);
            float pixelsPerDegree = Mathf.Clamp(
                (height * 0.5f /
                 Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad)) *
                Mathf.Deg2Rad,
                6f,
                20f);

            UpdateTargetInfo(aircraft, settings);
            _markerLabels.Clear();

            GUI.depth = -900;
            Color oldColor = GUI.color;
            GUI.color = Color.white;

            bool drawAttitude = _boresightOnScreen &&
                                rawCx > -40f &&
                                rawCx < width + 40f &&
                                rawCy > -40f &&
                                rawCy < height + 40f;
            if (drawAttitude && true)
            {
                float offX = 0f;
                float offY = 0f;
                float compScale = 1f;
                Matrix4x4 oldMatrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(
                    bank,
                    new Vector2(rawCx + offX, rawCy + offY));
                DrawPitchLadder(
                    profile,
                    rawCx + offX,
                    rawCy + offY,
                    pitch,
                    pixelsPerDegree,
                    glyph * compScale,
                    color,
                    pixel);
                GUI.matrix = oldMatrix;
            }

            if (drawAttitude && true)
            {
                float offX = 0f;
                float offY = 0f;
                float compScale = 1f;
                Matrix4x4 oldMatrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(
                    bank,
                    new Vector2(rawCx + offX, rawCy + offY));
                DrawHorizonLine(
                    profile,
                    rawCx + offX,
                    rawCy + offY,
                    pitch,
                    pixelsPerDegree,
                    glyph * compScale,
                    color);
                GUI.matrix = oldMatrix;
            }

            if (drawAttitude && true)
            {
                DrawWaterline(
                    rawCx + 0f,
                    rawCy + 0f,
                    glyph * 1f,
                    color);
            }

            if (drawAttitude && true)
            {
                DrawBankScale(
                    profile,
                    rawCx + 0f,
                    rawCy + 0f,
                    bank,
                    glyph * 1f,
                    color);
            }

            if (_fpmVisible && true)
            {
                DrawFlightPathMarker(
                    glyph * 1f,
                    color,
                    0f,
                    0f);
            }

            float tapeY = Mathf.Max(height * 0.055f, 24f);
            if (true)
            {
                DrawHeadingTape(
                    profile,
                    width * 0.5f + 0f,
                    tapeY + 0f,
                    heading,
                    glyph * 1f,
                    color,
                    pixel);
            }

            if (profile.ShowTopCourseLine)
            {
                DrawTopCourseLine(
                    profile,
                    width * 0.5f,
                    tapeY,
                    heading,
                    glyph,
                    color,
                    pixel);
            }

            if (profile.ShowCompactBank)
            {
                DrawCompactBank(
                    width * 0.5f,
                    tapeY - glyph * 2.15f,
                    bank,
                    glyph,
                    color);
            }

            Rect speedRect;
            Rect altitudeRect;
            DrawSpeedAltitudeBoxes(
                aircraft,
                settings,
                profile,
                fixedCx,
                fixedCy,
                width,
                height,
                glyph,
                color,
                pixel,
                pixelGlyph,
                out speedRect,
                out altitudeRect);

            if (true)
            {
                DrawVerticalTape(
                    speedRect,
                    GetDisplayedSpeedValue(),
                    GetSpeedTapeStep(),
                    1,
                    color,
                    pixel,
                    true);
            }

            if (true)
            {
                DrawVerticalTape(
                    altitudeRect,
                    GetDisplayedAltitudeValue(),
                    GetAltitudeTapeStep(),
                    1,
                    color,
                    pixel,
                    false);
            }

            DrawPerformanceBlock(
                aircraft,
                settings,
                profile,
                true
                    ? speedRect
                    : altitudeRect,
                altitudeRect,
                glyph,
                color,
                pixel);
            if (settings.Density == ReferenceHudDensity.Information &&
                true)
            {
                DrawRightBlock(
                    aircraft,
                    settings,
                    profile,
                    width,
                    height,
                    fixedCy,
                    glyph,
                    color,
                    pixel,
                    pixelGlyph);
            }

            if (true)
            {
                DrawTargetMarkers(
                    aircraft,
                    projectCamera,
                    settings,
                    width,
                    height,
                    glyph * 1f,
                    pixel,
                    0f,
                    0f);
            }

            if (true)
            {
                DrawTargetDesignator(
                    aircraft,
                    projectCamera,
                    settings,
                    width,
                    height,
                    glyph * 1f,
                    color,
                    pixel,
                    0f,
                    0f);
            }

            if (settings.ShowGunSight &&
                true)
            {
                DrawGunSight(
                    aircraft,
                    projectCamera,
                    settings,
                    width,
                    height,
                    glyph * 1f,
                    color,
                    pixel,
                    0f,
                    0f);
            }

            GUI.color = oldColor;
            _wasVisible = true;
        }

        public void Dispose()
        {
            _font.Dispose();
            if (_lineTexture != null)
            {
                UnityEngine.Object.Destroy(_lineTexture);
                _lineTexture = null;
            }
        }

        private void EnsureFont()
        {
            if (_fontRequested)
            {
                return;
            }

            _fontRequested = true;
            _font.EnsureLoaded(null);
        }

        private bool UpdateState(
            Aircraft aircraft,
            Camera camera,
            float width,
            float height)
        {
            Transform cockpit = aircraft.cockpit != null
                ? aircraft.cockpit.transform
                : aircraft.transform;
            if (cockpit == null)
            {
                return false;
            }

            Vector3 hudCenterWorld =
                cockpit.position + cockpit.forward * 4000f;
            Vector3 hudCenter = camera.WorldToScreenPoint(hudCenterWorld);
            bool inFront = hudCenter.z > 0.01f;
            float targetX;
            float targetY;
            if (inFront)
            {
                targetX = hudCenter.x;
                targetY = height - hudCenter.y;
            }
            else
            {
                Vector3 local = camera.transform.InverseTransformPoint(
                    hudCenterWorld);
                Vector2 direction = new Vector2(local.x, local.y);
                if (direction.sqrMagnitude < 0.0001f)
                {
                    direction = new Vector2(0f, -1f);
                }

                float halfWidth = Mathf.Max(
                    80f,
                    width * 0.5f - Mathf.Min(140f, width * 0.1f));
                float halfHeight = Mathf.Max(
                    80f,
                    height * 0.5f - Mathf.Min(120f, height * 0.1f));
                float edgeScale = Mathf.Min(
                    halfWidth / Mathf.Max(Mathf.Abs(direction.x), 1f),
                    halfHeight / Mathf.Max(Mathf.Abs(direction.y), 1f));
                targetX = width * 0.5f + direction.x * edgeScale;
                targetY = height * 0.5f - direction.y * edgeScale;
            }

            float targetPitch = -Mathf.DeltaAngle(
                0f,
                cockpit.eulerAngles.x);
            float targetBank = Mathf.DeltaAngle(
                0f,
                camera.transform.eulerAngles.z);
            float targetHeading = cockpit.eulerAngles.y;
            float targetFov = camera.fieldOfView;

            float dt = Mathf.Clamp(
                Time.unscaledDeltaTime,
                0.0005f,
                0.1f);
            float positionSmooth = 1f - Mathf.Exp(-dt / 0.04f);
            float angleSmooth = 1f - Mathf.Exp(-dt / 0.045f);
            bool snap = !_stateInitialized ||
                        !_wasVisible ||
                        Time.frameCount - _stateFrame > 2;
            _stateFrame = Time.frameCount;
            if (snap)
            {
                _hudX = targetX;
                _hudY = targetY;
                _pitch = targetPitch;
                _bank = targetBank;
                _heading = targetHeading;
                _fieldOfView = targetFov;
            }
            else
            {
                _hudX = Mathf.Lerp(_hudX, targetX, positionSmooth);
                _hudY = Mathf.Lerp(_hudY, targetY, positionSmooth);
                _pitch += Mathf.DeltaAngle(_pitch, targetPitch) *
                          angleSmooth;
                _bank += Mathf.DeltaAngle(_bank, targetBank) *
                         angleSmooth;
                _heading += Mathf.DeltaAngle(_heading, targetHeading) *
                            angleSmooth;
                _fieldOfView = Mathf.Lerp(
                    _fieldOfView,
                    targetFov,
                    angleSmooth);
            }

            _stateInitialized = true;
            _boresightOnScreen = inFront &&
                                 targetX >= 0f &&
                                 targetX <= width &&
                                 targetY >= 0f &&
                                 targetY <= height;

            float targetSpeed = aircraft.speed;
            float targetAltitude = aircraft.transform.position.GlobalY();
            PlayerSettings.UnitSystem units = PlayerSettings.unitSystem;
            if (!_tapeInitialized || _tapeUnitSystem != units)
            {
                _displayedSpeedMps = targetSpeed;
                _displayedAltitudeMeters = targetAltitude;
                _tapeInitialized = true;
                _tapeUnitSystem = units;
            }
            else
            {
                float tapeSmooth = 1f - Mathf.Exp(-dt / 0.12f);
                _displayedSpeedMps = Mathf.Lerp(
                    _displayedSpeedMps,
                    targetSpeed,
                    tapeSmooth);
                _displayedAltitudeMeters = Mathf.Lerp(
                    _displayedAltitudeMeters,
                    targetAltitude,
                    tapeSmooth);
            }

            bool hadFpm = _fpmVisible;
            _fpmVisible = false;
            Rigidbody body = aircraft.cockpit != null &&
                             aircraft.cockpit.rb != null
                ? aircraft.cockpit.rb
                : aircraft.rb;
            if (body != null && aircraft.speed > 10f)
            {
                Vector3 velocity = body.velocity;
                if (Vector3.Dot(
                        camera.transform.forward,
                        velocity) > 0.01f)
                {
                    Vector3 fpm = camera.WorldToScreenPoint(
                        cockpit.position + velocity * 1000f);
                    if (fpm.z > 0.01f)
                    {
                        float fpmX = fpm.x;
                        float fpmY = height - fpm.y;
                        if (snap || !hadFpm)
                        {
                            _fpmX = fpmX;
                            _fpmY = fpmY;
                        }
                        else
                        {
                            _fpmX = Mathf.Lerp(
                                _fpmX,
                                fpmX,
                                positionSmooth);
                            _fpmY = Mathf.Lerp(
                                _fpmY,
                                fpmY,
                                positionSmooth);
                        }

                        _fpmVisible = true;
                    }
                }
            }

            return true;
        }

        private static readonly ReferenceHudStyleProfile[] Profiles =
            CreateProfiles();

        private static ReferenceHudStyleProfile[] CreateProfiles()
        {
            ReferenceHudStyleProfile[] profiles =
                new ReferenceHudStyleProfile[7];
            for (int i = 0; i < profiles.Length; i++)
            {
                profiles[i] = BuildProfile((ReferenceHudStyle)i);
            }

            return profiles;
        }

        private static ReferenceHudStyleProfile GetProfile(
            ReferenceHudStyle style)
        {
            int index = (int)style;
            if (index < 0 || index >= Profiles.Length)
            {
                index = (int)ReferenceHudStyle.Generic;
            }

            return Profiles[index];
        }

        private static ReferenceHudStyleProfile BuildProfile(
            ReferenceHudStyle style)
        {
            ReferenceHudStyleProfile profile =
                new ReferenceHudStyleProfile
                {
                    Style = style
                };
            switch (style)
            {
                case ReferenceHudStyle.Tomcat:
                    profile.TapeWidthFraction = 0.62f;
                    profile.BankRadiusFraction = 0.22f;
                    profile.BankTickStep = 15;
                    profile.ShowLadderHooks = true;
                    profile.DashedNegativeRungs = true;
                    profile.LadderHalfWidthFraction = 0.16f;
                    profile.LadderSpan = 25;
                    profile.BoxOffsetFraction = 0.30f;
                    break;
                case ReferenceHudStyle.Hornet:
                    profile.TapeWidthFraction = 0.44f;
                    profile.ShowBankScale = false;
                    profile.ShowCompactBank = true;
                    profile.LadderHalfWidthFraction = 0.13f;
                    profile.LadderSpan = 15;
                    profile.StackSpeedAltitude = true;
                    profile.BoxOffsetFraction = 0.30f;
                    profile.TextScale = 0.96f;
                    break;
                case ReferenceHudStyle.Herc:
                    profile.TapeWidthFraction = 0.68f;
                    profile.BankRadiusFraction = 0.24f;
                    profile.BankTickStep = 15;
                    profile.ShowLadderHooks = true;
                    profile.LadderHalfWidthFraction = 0.17f;
                    profile.LadderSpan = 25;
                    profile.BoxOffsetFraction = 0.30f;
                    profile.TextScale = 1.08f;
                    break;
                case ReferenceHudStyle.Thunder:
                    profile.TapeWidthFraction = 0.48f;
                    profile.BankRadiusFraction = 0.20f;
                    profile.BankTickStep = 15;
                    profile.DashedNegativeRungs = true;
                    profile.LadderHalfWidthFraction = 0.14f;
                    profile.LadderSpan = 20;
                    profile.BoxOffsetFraction = 0.285f;
                    profile.ShowTopCourseLine = true;
                    break;
                case ReferenceHudStyle.Generic:
                case ReferenceHudStyle.Viper:
                default:
                    profile.TapeWidthFraction = 0.54f;
                    profile.BankRadiusFraction = 0.20f;
                    profile.BankTickStep = 15;
                    profile.LadderHalfWidthFraction = 0.15f;
                    profile.LadderSpan = 20;
                    profile.BoxOffsetFraction = 0.285f;
                    break;
            }

            return profile;
        }

        private void DrawPitchLadder(
            ReferenceHudStyleProfile profile,
            float cx,
            float cy,
            float pitch,
            float pixelsPerDegree,
            float glyph,
            Color color,
            bool pixel)
        {
            float halfWidth = Mathf.Min(
                Screen.width * profile.LadderHalfWidthFraction,
                260f);
            float centerGap = halfWidth * 0.24f;
            int centerAngle = Mathf.RoundToInt(pitch / 5f) * 5;
            int span = profile.LadderSpan;
            for (int angle = centerAngle - span;
                 angle <= centerAngle + span;
                 angle += 5)
            {
                if (angle == 0)
                {
                    continue;
                }

                float y = cy + (pitch - angle) * pixelsPerDegree;
                if (y < -40f || y > Screen.height + 40f)
                {
                    continue;
                }

                float distance = Mathf.Abs(angle - pitch);
                float lineAlpha = Mathf.Lerp(
                    1f,
                    0.44f,
                    Mathf.Clamp01(distance / (span * 1.35f)));
                float edgeDistance = Mathf.Abs(y - cy) /
                                     (Screen.height * 0.5f);
                lineAlpha *= 1f - Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(0.72f, 1f, edgeDistance));
                if (lineAlpha <= 0.02f)
                {
                    continue;
                }

                bool major = Mathf.Abs(angle % 10) == 0;
                float rung = halfWidth * (major ? 1f : 0.68f);
                float thickness = Mathf.Max(1.5f, glyph * 0.09f);
                Color rungColor = color;
                rungColor.a *= lineAlpha;
                if (angle < 0 && profile.DashedNegativeRungs)
                {
                    DrawDashedLine(
                        cx - rung,
                        y,
                        cx - centerGap,
                        y,
                        thickness,
                        rungColor,
                        glyph * 0.35f,
                        glyph * 0.22f);
                    DrawDashedLine(
                        cx + centerGap,
                        y,
                        cx + rung,
                        y,
                        thickness,
                        rungColor,
                        glyph * 0.35f,
                        glyph * 0.22f);
                }
                else
                {
                    DrawLine(
                        cx - rung,
                        y,
                        cx - centerGap,
                        y,
                        thickness,
                        rungColor);
                    DrawLine(
                        cx + centerGap,
                        y,
                        cx + rung,
                        y,
                        thickness,
                        rungColor);
                }

                if (major && profile.ShowLadderHooks)
                {
                    float tick = glyph * 0.30f;
                    DrawLine(
                        cx - rung,
                        y,
                        cx - rung,
                        y + tick,
                        thickness,
                        rungColor);
                    DrawLine(
                        cx + rung,
                        y,
                        cx + rung,
                        y + tick,
                        thickness,
                        rungColor);
                }

                if (!major)
                {
                    continue;
                }

                string label = Mathf.Abs(angle).ToString("0");
                float labelGlyph = glyph * 0.62f;
                float labelWidth = _font.Measure(
                    label,
                    labelGlyph,
                    pixel);
                Color labelColor = color;
                labelColor.a *= lineAlpha * 0.55f;
                _font.Draw(
                    label,
                    cx - rung - labelWidth - glyph * 0.42f,
                    y - labelGlyph * 0.55f,
                    labelGlyph,
                    labelColor,
                    pixel);
            }
        }

        private void DrawHorizonLine(
            ReferenceHudStyleProfile profile,
            float cx,
            float cy,
            float pitch,
            float pixelsPerDegree,
            float glyph,
            Color color)
        {
            float y = cy + pitch * pixelsPerDegree;
            float halfWidth = Mathf.Min(
                Screen.width * profile.LadderHalfWidthFraction * 1.35f,
                340f);
            float gap = halfWidth * 0.24f;
            float thickness = Mathf.Max(1.8f, glyph * 0.1f);
            Color horizonColor = color;
            horizonColor.a *= 0.95f;
            DrawLine(cx - halfWidth, y, cx - gap, y, thickness, horizonColor);
            DrawLine(cx + gap, y, cx + halfWidth, y, thickness, horizonColor);

            float tick = glyph * 0.42f;
            DrawLine(
                cx - halfWidth,
                y,
                cx - halfWidth,
                y + tick,
                thickness,
                horizonColor);
            DrawLine(
                cx + halfWidth,
                y,
                cx + halfWidth,
                y + tick,
                thickness,
                horizonColor);
        }

        private void DrawWaterline(
            float cx,
            float cy,
            float glyph,
            Color color)
        {
            Color waterlineColor = color;
            waterlineColor.a *= 0.92f;
            float thickness = Mathf.Max(1.4f, glyph * 0.08f);
            float arm = glyph * 1.35f;
            float inner = glyph * 0.28f;
            DrawLine(
                cx - arm,
                cy,
                cx - inner,
                cy,
                thickness,
                waterlineColor);
            DrawLine(
                cx + inner,
                cy,
                cx + arm,
                cy,
                thickness,
                waterlineColor);
            float hook = glyph * 0.26f;
            DrawLine(
                cx - arm,
                cy,
                cx - arm,
                cy + hook,
                thickness,
                waterlineColor);
            DrawLine(
                cx + arm,
                cy,
                cx + arm,
                cy + hook,
                thickness,
                waterlineColor);
            DrawLine(
                cx,
                cy - glyph * 0.12f,
                cx,
                cy + glyph * 0.12f,
                thickness,
                waterlineColor);
        }

        private void DrawFlightPathMarker(
            float glyph,
            Color color,
            float offsetX,
            float offsetY)
        {
            float fpmX = _fpmX + offsetX;
            float fpmY = _fpmY + offsetY;
            Color fpmColor = color;
            fpmColor.a *= 0.9f;
            float thickness = Mathf.Max(1.4f, glyph * 0.08f);
            DrawCircle(
                fpmX,
                fpmY,
                glyph * 0.58f,
                fpmColor,
                thickness,
                20);
            DrawLine(
                fpmX - glyph * 1.15f,
                fpmY,
                fpmX - glyph * 0.58f,
                fpmY,
                thickness,
                fpmColor);
            DrawLine(
                fpmX + glyph * 0.58f,
                fpmY,
                fpmX + glyph * 1.15f,
                fpmY,
                thickness,
                fpmColor);
            DrawLine(
                fpmX,
                fpmY - glyph * 0.58f,
                fpmX,
                fpmY - glyph * 1.05f,
                thickness,
                fpmColor);
        }

        private void DrawBankScale(
            ReferenceHudStyleProfile profile,
            float cx,
            float cy,
            float bank,
            float glyph,
            Color color)
        {
            if (!profile.ShowBankScale)
            {
                return;
            }

            float radius = Mathf.Min(
                Screen.width,
                Screen.height) * profile.BankRadiusFraction;
            float thickness = Mathf.Max(1.2f, glyph * 0.07f);
            Color tickColor = color;
            tickColor.a *= 0.55f;
            for (int angle = -60; angle <= 60;
                 angle += profile.BankTickStep)
            {
                float radians = (-90f + angle) * Mathf.Deg2Rad;
                float cos = Mathf.Cos(radians);
                float sin = Mathf.Sin(radians);
                float length = Mathf.Abs(angle) == 30 || angle == 0
                    ? glyph * 0.75f
                    : glyph * 0.48f;
                DrawLine(
                    cx + cos * radius,
                    cy + sin * radius,
                    cx + cos * (radius - length),
                    cy + sin * (radius - length),
                    thickness,
                    tickColor);
            }

            float pointerRadians = (-90f + bank) * Mathf.Deg2Rad;
            float pointerX = cx + Mathf.Cos(pointerRadians) * radius;
            float pointerY = cy + Mathf.Sin(pointerRadians) * radius;
            float wing = glyph * 0.36f;
            Color pointerColor = color;
            pointerColor.a *= 0.85f;
            DrawLine(
                pointerX - wing,
                pointerY,
                pointerX,
                pointerY + glyph * 0.48f,
                thickness * 1.25f,
                pointerColor);
            DrawLine(
                pointerX + wing,
                pointerY,
                pointerX,
                pointerY + glyph * 0.48f,
                thickness * 1.25f,
                pointerColor);
        }

        private void DrawCompactBank(
            float cx,
            float y,
            float bank,
            float glyph,
            Color color)
        {
            Color tickColor = color;
            tickColor.a *= 0.45f;
            for (int angle = -30; angle <= 30; angle += 10)
            {
                float x = cx + angle * glyph * 0.34f;
                DrawLine(
                    x,
                    y,
                    x,
                    y + (angle == 0 ? glyph * 0.34f : glyph * 0.2f),
                    Mathf.Max(1f, glyph * 0.06f),
                    tickColor);
            }

            float pointerX = cx + Mathf.Clamp(bank, -30f, 30f) *
                             glyph * 0.34f;
            Color pointerColor = color;
            pointerColor.a *= 0.85f;
            DrawLine(
                pointerX,
                y - glyph * 0.25f,
                pointerX - glyph * 0.2f,
                y,
                Mathf.Max(1.2f, glyph * 0.07f),
                pointerColor);
            DrawLine(
                pointerX,
                y - glyph * 0.25f,
                pointerX + glyph * 0.2f,
                y,
                Mathf.Max(1.2f, glyph * 0.07f),
                pointerColor);
        }

        private void DrawHeadingTape(
            ReferenceHudStyleProfile profile,
            float cx,
            float tapeY,
            float heading,
            float glyph,
            Color color,
            bool pixel)
        {
            float tapeWidth = Mathf.Min(
                Screen.width * profile.TapeWidthFraction,
                800f);
            float halfWidth = tapeWidth * 0.5f;
            float perDegree = tapeWidth / TapeSpanDegrees;
            float start = Mathf.Floor(
                (heading - TapeSpanDegrees * 0.5f) / 5f) * 5f;
            float end = heading + TapeSpanDegrees * 0.5f;
            for (float value = start; value <= end; value += 5f)
            {
                float delta = Mathf.DeltaAngle(heading, value);
                float x = cx + delta * perDegree;
                if (x < cx - halfWidth || x > cx + halfWidth)
                {
                    continue;
                }

                float edge = Mathf.Abs(x - cx) / halfWidth;
                float alpha = 1f - Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(0.62f, 1f, edge));
                if (alpha <= 0.01f)
                {
                    continue;
                }

                Color faded = color;
                faded.a *= alpha;
                int rounded = Mathf.RoundToInt(value);
                bool major = Mathf.Abs(rounded % 10) == 0;
                float tick = major ? glyph * 0.62f : glyph * 0.36f;
                DrawLine(
                    x,
                    tapeY,
                    x,
                    tapeY - tick,
                    major ? 1.6f : 1.1f,
                    faded);
                if (major)
                {
                    Color labelColor = faded;
                    labelColor.a *= 0.86f;
                    _font.DrawCentered(
                        NormalizeHeading(value).ToString("000"),
                        x,
                        tapeY - tick - glyph * 0.92f,
                        glyph * 0.68f,
                        labelColor,
                        pixel);
                }
            }

            float caret = glyph * 0.34f;
            DrawLine(
                cx,
                tapeY + glyph * 0.62f,
                cx - caret,
                tapeY + glyph * 0.16f,
                1.6f,
                color);
            DrawLine(
                cx,
                tapeY + glyph * 0.62f,
                cx + caret,
                tapeY + glyph * 0.16f,
                1.6f,
                color);

            string readout = NormalizeHeading(heading).ToString("000");
            float readoutGlyph = glyph * 0.84f;
            float readoutWidth = Mathf.Max(
                glyph * 3.2f,
                _font.Measure(readout, readoutGlyph, pixel) +
                glyph * 1.1f);
            DrawReadoutBox(
                cx,
                tapeY + glyph * 1.15f,
                readoutWidth,
                glyph * 1.55f,
                readout,
                readoutGlyph,
                color,
                pixel);
        }

        private void DrawTopCourseLine(
            ReferenceHudStyleProfile profile,
            float cx,
            float tapeY,
            float heading,
            float glyph,
            Color color,
            bool pixel)
        {
            float tapeWidth = Mathf.Min(
                Screen.width * profile.TapeWidthFraction,
                800f);
            float y = Mathf.Max(4f, tapeY - glyph * 2.65f);
            _font.Draw(
                "HDC " + NormalizeHeading(heading).ToString("000"),
                cx - tapeWidth * 0.5f,
                y,
                glyph * 0.62f,
                WithAlpha(color, 0.78f),
                pixel);
            _font.DrawRight(
                "CRS " + NormalizeHeading(heading).ToString("000"),
                cx + tapeWidth * 0.5f,
                y,
                glyph * 0.62f,
                WithAlpha(color, 0.78f),
                pixel);
        }

        private void DrawSpeedAltitudeBoxes(
            Aircraft aircraft,
            ReferenceHudSettings settings,
            ReferenceHudStyleProfile profile,
            float fixedCx,
            float fixedCy,
            float width,
            float height,
            float glyph,
            Color color,
            bool pixel,
            float pixelGlyph,
            out Rect speedRect,
            out Rect altitudeRect)
        {
            string speedText = UnitConverter.SpeedReading(
                _displayedSpeedMps);
            string altitudeText = UnitConverter.AltitudeReading(
                _displayedAltitudeMeters);
            float speedScale = 1f;
            float altitudeScale = 1f;
            float speedGlyph = glyph * speedScale;
            float altitudeGlyph = glyph * altitudeScale;
            float speedBoxGlyph = (pixel ? pixelGlyph : glyph) * speedScale;
            float altitudeBoxGlyph = (pixel ? pixelGlyph : glyph) *
                                     altitudeScale;
            float speedWidthValue = Mathf.Max(
                speedGlyph * 5.2f,
                _font.Measure(speedText, speedBoxGlyph, pixel) +
                speedGlyph * 1.1f);
            float altitudeWidthValue = Mathf.Max(
                altitudeGlyph * 5.2f,
                _font.Measure(altitudeText, altitudeBoxGlyph, pixel) +
                altitudeGlyph * 1.1f);
            float speedHeight = speedGlyph * 1.65f;
            float altitudeHeight = altitudeGlyph * 1.65f;
            float margin = Mathf.Max(18f, height * 0.022f);
            float speedOffX = 0f;
            float speedOffY = 0f;
            float altitudeOffX = 0f;
            float altitudeOffY = 0f;
            float speedCx;
            float altitudeCx;
            float speedCy;
            float altitudeCy;
            if (profile.StackSpeedAltitude)
            {
                float stackWidth = Mathf.Max(
                    speedWidthValue,
                    altitudeWidthValue);
                speedCx = margin + stackWidth * 0.5f + glyph * 0.35f;
                altitudeCx = speedCx;
                speedCy = Mathf.Clamp(
                    fixedCy - speedHeight * 0.65f,
                    speedHeight * 0.5f + margin,
                    height - speedHeight * 1.8f);
                altitudeCy = speedCy +
                             Mathf.Max(speedHeight, altitudeHeight) * 1.12f;
            }
            else
            {
                float offset = Mathf.Clamp(
                    width * profile.BoxOffsetFraction,
                    150f,
                    560f);
                speedCx = fixedCx - offset;
                altitudeCx = fixedCx + offset;
                speedCy = fixedCy;
                altitudeCy = fixedCy;
            }

            speedCx += speedOffX;
            speedCy += speedOffY;
            altitudeCx += altitudeOffX;
            altitudeCy += altitudeOffY;
            speedCx = Mathf.Clamp(
                speedCx,
                margin + speedWidthValue * 0.5f,
                width - margin - speedWidthValue * 0.5f);
            altitudeCx = Mathf.Clamp(
                altitudeCx,
                margin + altitudeWidthValue * 0.5f,
                width - margin - altitudeWidthValue * 0.5f);
            speedCy = Mathf.Clamp(
                speedCy,
                speedHeight * 0.5f + margin,
                height - speedHeight * 0.5f - margin);
            altitudeCy = Mathf.Clamp(
                altitudeCy,
                altitudeHeight * 0.5f + margin,
                height - altitudeHeight * 0.5f - margin);

            speedRect = new Rect(
                speedCx - speedWidthValue * 0.5f,
                speedCy - speedHeight * 0.5f,
                speedWidthValue,
                speedHeight);
            altitudeRect = new Rect(
                altitudeCx - altitudeWidthValue * 0.5f,
                altitudeCy - altitudeHeight * 0.5f,
                altitudeWidthValue,
                altitudeHeight);
            if (true)
            {
                speedRect = DrawValueBox(
                    speedCx,
                    speedCy,
                    speedWidthValue,
                    speedHeight,
                    speedText,
                    "SPD",
                    speedBoxGlyph,
                    speedGlyph,
                    color,
                    pixel);
            }

            if (true)
            {
                altitudeRect = DrawValueBox(
                    altitudeCx,
                    altitudeCy,
                    altitudeWidthValue,
                    altitudeHeight,
                    altitudeText,
                    "ALT",
                    altitudeBoxGlyph,
                    altitudeGlyph,
                    color,
                    pixel);
            }
        }

        private void DrawVerticalTape(
            Rect valueRect,
            float value,
            float step,
            float pixelsPerStep,
            Color color,
            bool pixel,
            bool leftSide)
        {
            float scale = 1f;
            float glyph = Mathf.Max(
                9f,
                valueRect.height * 0.52f * scale);
            float centerY = valueRect.center.y;
            float tapeX = leftSide
                ? valueRect.xMin - glyph * 1.2f
                : valueRect.xMax + glyph * 1.2f;
            float halfHeight = Screen.height * 0.12f * scale;
            int steps = 8;
            float pixelsPerUnit = halfHeight /
                                  (steps * Mathf.Max(0.001f, step)) *
                                  pixelsPerStep;
            if (pixelsPerUnit <= 0.01f)
            {
                return;
            }

            Color tapeColor = color;
            float firstTick = Mathf.Floor(value / step) * step -
                              steps * step;
            float lastTick = value + steps * step;
            for (float tickValue = firstTick;
                 tickValue <= lastTick;
                 tickValue += step)
            {
                float delta = tickValue - value;
                float y = centerY - delta * pixelsPerUnit;
                if (y < centerY - halfHeight || y > centerY + halfHeight)
                {
                    continue;
                }

                float edge = Mathf.Abs(y - centerY) / halfHeight;
                float alpha = 1f - Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(0.65f, 1f, edge));
                if (alpha <= 0.02f)
                {
                    continue;
                }

                Color faded = tapeColor;
                faded.a *= alpha;
                int tickIndex = Mathf.RoundToInt(tickValue / step);
                bool major = Mathf.Abs(tickIndex % 2) == 0;
                float tick = major ? glyph * 0.55f : glyph * 0.3f;
                DrawLine(
                    tapeX,
                    y,
                    leftSide ? tapeX - tick : tapeX + tick,
                    y,
                    major ? 1.5f : 1f,
                    faded);
                if (major && Mathf.Abs(delta) > step * 0.2f)
                {
                    string label = Mathf.RoundToInt(tickValue)
                        .ToString("0");
                    Color labelColor = faded;
                    labelColor.a *= 0.8f;
                    if (leftSide)
                    {
                        _font.DrawRight(
                            label,
                            tapeX - tick - glyph * 0.25f,
                            y - glyph * 0.38f,
                            glyph * 0.62f,
                            labelColor,
                            pixel);
                    }
                    else
                    {
                        _font.Draw(
                            label,
                            tapeX + tick + glyph * 0.25f,
                            y - glyph * 0.38f,
                            glyph * 0.62f,
                            labelColor,
                            pixel);
                    }
                }
            }

            DrawLine(
                tapeX,
                centerY - glyph * 0.5f,
                tapeX,
                centerY + glyph * 0.5f,
                2f,
                tapeColor);
            DrawLine(
                tapeX,
                centerY,
                leftSide ? tapeX + glyph * 0.45f : tapeX - glyph * 0.45f,
                centerY,
                2f,
                tapeColor);
        }

        private float GetDisplayedSpeedValue()
        {
            return PlayerSettings.unitSystem ==
                   PlayerSettings.UnitSystem.Imperial
                ? _displayedSpeedMps * 1.94384f
                : _displayedSpeedMps * 3.6f;
        }

        private static float GetSpeedTapeStep()
        {
            return PlayerSettings.unitSystem ==
                   PlayerSettings.UnitSystem.Imperial
                ? 20f
                : 10f;
        }

        private float GetDisplayedAltitudeValue()
        {
            return PlayerSettings.unitSystem ==
                   PlayerSettings.UnitSystem.Imperial
                ? _displayedAltitudeMeters * 3.28084f
                : _displayedAltitudeMeters;
        }

        private static float GetAltitudeTapeStep()
        {
            return PlayerSettings.unitSystem ==
                   PlayerSettings.UnitSystem.Imperial
                ? 500f
                : 100f;
        }


        private Rect DrawValueBox(
            float cx,
            float cy,
            float boxWidth,
            float boxHeight,
            string text,
            string label,
            float textGlyph,
            float glyph,
            Color color,
            bool pixel)
        {
            Rect rect = new Rect(
                cx - boxWidth * 0.5f,
                cy - boxHeight * 0.5f,
                boxWidth,
                boxHeight);
            Color boxColor = color;
            boxColor.a *= 0.86f;
            DrawBracketBox(
                rect,
                boxColor,
                Mathf.Max(1.3f, glyph * 0.075f));
            _font.DrawCentered(
                text,
                cx,
                rect.y + (rect.height - textGlyph) * 0.52f,
                textGlyph,
                color,
                pixel);
            _font.DrawCentered(
                label,
                cx,
                rect.y - glyph * 0.9f,
                glyph * 0.5f,
                WithAlpha(color, 0.62f),
                pixel);
            return rect;
        }

        private void DrawReadoutBox(
            float cx,
            float cy,
            float boxWidth,
            float boxHeight,
            string text,
            float textGlyph,
            Color color,
            bool pixel)
        {
            Rect rect = new Rect(
                cx - boxWidth * 0.5f,
                cy - boxHeight * 0.5f,
                boxWidth,
                boxHeight);
            DrawBracketBox(
                rect,
                WithAlpha(color, 0.8f),
                Mathf.Max(1.2f, textGlyph * 0.075f));
            _font.DrawCentered(
                text,
                cx,
                rect.y + (rect.height - textGlyph) * 0.52f,
                textGlyph,
                color,
                pixel);
        }

        private void DrawPerformanceBlock(
            Aircraft aircraft,
            ReferenceHudSettings settings,
            ReferenceHudStyleProfile profile,
            Rect speedRect,
            Rect altitudeRect,
            float glyph,
            Color color,
            bool pixel)
        {
            if (!true)
            {
                return;
            }

            glyph *= 1f;
            color = color;
            float line = glyph * 0.98f;
            Rect anchor = profile.StackSpeedAltitude
                ? altitudeRect
                : speedRect;
            float x = speedRect.x +
                      0f;
            float y = anchor.yMax + glyph * 0.58f +
                      0f;
            if (y + line * 3f > Screen.height - glyph * 0.5f)
            {
                y = speedRect.yMin - line * 3f - glyph * 0.58f;
            }

            Color blockColor = color;
            blockColor.a *= 0.82f;
            float labelGlyph = glyph * 0.68f;
            float valueGlyph = glyph * 0.78f;
            float valueX = x + glyph * 2.4f;

            DrawLabelValue(
                "MODE",
                settings.ModeLabel,
                x,
                y,
                valueX,
                labelGlyph,
                valueGlyph,
                blockColor,
                pixel);
            float g = aircraft.gForce;
            string mach = "0.00";
            float speedOfSound = LevelInfo.GetSpeedOfSound(
                aircraft.GlobalPosition().y);
            if (speedOfSound > 1f)
            {
                mach = (aircraft.speed / speedOfSound).ToString("0.00");
            }

            Rigidbody body = aircraft.cockpit != null &&
                             aircraft.cockpit.rb != null
                ? aircraft.cockpit.rb
                : aircraft.rb;
            bool aoaValid = body != null &&
                            aircraft.cockpit != null &&
                            aircraft.speed > 10f &&
                            body.velocity.magnitude > 3f &&
                            aircraft.radarAlt > 1.5f;
            if (aoaValid)
            {
                Vector3 localVelocity =
                    aircraft.cockpit.transform.InverseTransformDirection(
                        body.velocity);
                float aoa = Mathf.Atan2(
                                localVelocity.y,
                                localVelocity.z) * -Mathf.Rad2Deg;
                if (!_aoaInitialized)
                {
                    _displayedAoa = aoa;
                    _aoaInitialized = true;
                }
                else
                {
                    float smooth = 1f - Mathf.Exp(
                        -Mathf.Max(0.0001f, Time.unscaledDeltaTime) /
                        0.15f);
                    _displayedAoa = Mathf.LerpAngle(
                        _displayedAoa,
                        aoa,
                        smooth);
                }
            }
            else
            {
                _aoaInitialized = false;
                _displayedAoa = 0f;
            }

            DrawLabelValue(
                "G",
                g.ToString("0.0"),
                x,
                y + line,
                valueX,
                labelGlyph,
                valueGlyph,
                blockColor,
                pixel);
            DrawLabelValue(
                "M",
                mach,
                x,
                y + line * 2f,
                valueX,
                labelGlyph,
                valueGlyph,
                blockColor,
                pixel);
            DrawLabelValue(
                "A",
                aoaValid
                    ? _displayedAoa.ToString("0.0") + "\u00B0"
                    : "--",
                x,
                y + line * 3f,
                valueX,
                labelGlyph,
                valueGlyph,
                blockColor,
                pixel);
        }

        private void DrawLabelValue(
            string label,
            string value,
            float labelX,
            float y,
            float valueX,
            float labelGlyph,
            float valueGlyph,
            Color color,
            bool pixel)
        {
            _font.Draw(
                label,
                labelX,
                y,
                labelGlyph,
                color,
                pixel);
            _font.Draw(
                value,
                valueX,
                y - valueGlyph * 0.06f,
                valueGlyph,
                color,
                pixel);
        }

        private void DrawRightBlock(
            Aircraft aircraft,
            ReferenceHudSettings settings,
            ReferenceHudStyleProfile profile,
            float width,
            float height,
            float fixedCy,
            float glyph,
            Color color,
            bool pixel,
            float pixelGlyph)
        {
            float right = width - Mathf.Max(30f, width * 0.025f) +
                          0f;
            float y = Mathf.Clamp(
                fixedCy - height * 0.17f +
                0f,
                12f,
                height * 0.60f);
            float line = glyph * 1.22f *
                         1f;
            float textGlyph = (pixel ? pixelGlyph : glyph) *
                              1f;
            color = color;
            string range = _targetInfo.HasTarget
                ? UnitConverter.DistanceReading(_targetInfo.Range)
                : "--";
            string bearing = _targetInfo.HasTarget
                ? _targetInfo.Bearing.ToString("000")
                : "--";
            string ttg = FormatTtg(_targetInfo);
            string eta = FormatEta(_targetInfo);
            string vc = FormatVerticalSpeed(aircraft);
            string vr = UnitConverter.AltitudeReading(aircraft.radarAlt);
            string time = DateTime.Now.ToString("HH:mm:ss");
            string heading = NormalizeHeading(_heading).ToString("000");

            _builder.Length = 0;
            switch (profile.Style)
            {
                case ReferenceHudStyle.Tomcat:
                    AppendLine("BRG " + bearing);
                    AppendLine("RNG " + range);
                    AppendLine("VC " + vc);
                    AppendLine("VR " + vr);
                    AppendLine("TTG " + ttg);
                    AppendLine("ETA " + eta);
                    AppendLine("BARO " + settings.Baro);
                    break;
                case ReferenceHudStyle.Viper:
                    AppendLine("STPT 1");
                    AppendLine("CRS " + heading);
                    AppendLine("TIME " + time);
                    AppendLine("RNG " + range);
                    AppendLine("TTG " + ttg);
                    AppendLine("ETA " + eta);
                    break;
                case ReferenceHudStyle.Hornet:
                    AppendLine("STPT 1");
                    AppendLine("TIME " + time);
                    AppendLine("RNG " + range);
                    AppendLine("TTG " + ttg);
                    AppendLine("WPT 1");
                    break;
                case ReferenceHudStyle.Herc:
                    AppendLine("RNG " + range);
                    AppendLine("TTG " + ttg);
                    AppendLine("ETA " + eta);
                    AppendLine("TIME " + time);
                    break;
                case ReferenceHudStyle.Thunder:
                    AppendLine("HDC " + heading);
                    AppendLine("CRS " + heading);
                    AppendLine("TTG " + ttg);
                    AppendLine("XTK 0.0");
                    AppendLine("WP 1");
                    AppendLine("RNG " + range);
                    break;
                default:
                    AppendLine("RNG " + range);
                    AppendLine("CRS " + heading);
                    AppendLine("TIME " + time);
                    AppendLine("TTG " + ttg);
                    AppendLine("ETA " + eta);
                    AppendLine("BARO " + settings.Baro);
                    break;
            }

            string[] lines = _builder.ToString().Split(
                new[] { '\n' },
                StringSplitOptions.RemoveEmptyEntries);
            Color blockColor = color;
            blockColor.a *= 0.9f;
            for (int i = 0; i < lines.Length; i++)
            {
                _font.DrawRight(
                    lines[i],
                    right,
                    y + i * line,
                    textGlyph,
                    blockColor,
                    pixel);
            }
        }

        private void DrawTargetDesignator(
            Aircraft aircraft,
            Camera camera,
            ReferenceHudSettings settings,
            float width,
            float height,
            float glyph,
            Color color,
            bool pixel,
            float offsetX,
            float offsetY)
        {
            Unit target = GetSelectedTarget(aircraft, settings);
            if (target == null || target.transform == null)
            {
                return;
            }

            Vector2 screen;
            if (!TryProjectScreen(
                    camera,
                    target.transform.position,
                    height,
                    out screen))
            {
                return;
            }

            float x = screen.x + offsetX;
            float y = screen.y + offsetY;
            float size = Mathf.Max(12f, glyph * 2.4f);
            float arm = size * 0.38f;
            float thickness = Mathf.Max(1.4f, glyph * 0.08f);
            Color designatorColor = color;
            designatorColor.a *= 0.95f;
            DrawLine(x - size, y - size, x - size + arm, y - size,
                thickness, designatorColor);
            DrawLine(x - size, y - size, x - size, y - size + arm,
                thickness, designatorColor);
            DrawLine(x + size - arm, y - size, x + size, y - size,
                thickness, designatorColor);
            DrawLine(x + size, y - size, x + size, y - size + arm,
                thickness, designatorColor);
            DrawLine(x - size, y + size, x - size + arm, y + size,
                thickness, designatorColor);
            DrawLine(x - size, y + size - arm, x - size, y + size,
                thickness, designatorColor);
            DrawLine(x + size - arm, y + size, x + size, y + size,
                thickness, designatorColor);
            DrawLine(x + size, y + size - arm, x + size, y + size,
                thickness, designatorColor);

            float range = Vector3.Distance(
                aircraft.transform.position,
                target.transform.position);
            float labelGlyph = glyph * 0.52f;
            _font.DrawCentered(
                "TGT",
                x,
                y - size - labelGlyph * 1.3f,
                labelGlyph,
                designatorColor,
                pixel);
            _font.DrawCentered(
                UnitConverter.DistanceReading(range),
                x,
                y + size + labelGlyph * 0.25f,
                labelGlyph,
                WithAlpha(designatorColor, 0.8f),
                pixel);
        }

        private void DrawGunSight(
            Aircraft aircraft,
            Camera camera,
            ReferenceHudSettings settings,
            float width,
            float height,
            float glyph,
            Color color,
            bool pixel,
            float offsetX,
            float offsetY)
        {
            WeaponStation station = null;
            try
            {
                station = aircraft.weaponManager != null
                    ? aircraft.weaponManager.currentWeaponStation
                    : null;
            }
            catch
            {
                station = null;
            }

            if (station == null ||
                station.WeaponInfo == null ||
                !station.WeaponInfo.gun ||
                station.Ammo <= 0)
            {
                return;
            }

            Vector3 gunForward;
            try
            {
                gunForward = CoffinWeaponEnvelope.GetGunForward(
                    aircraft,
                    station);
            }
            catch
            {
                gunForward = aircraft.transform.forward;
            }

            Vector3 boresightWorld =
                aircraft.transform.position + gunForward * 3000f;
            Vector2 boresightScreen;
            if (!TryProjectScreen(
                    camera,
                    boresightWorld,
                    height,
                    out boresightScreen))
            {
                return;
            }

            Vector2 boresight = new Vector2(
                boresightScreen.x + offsetX,
                boresightScreen.y + offsetY);
            CoffinGunPipSettings pip = settings.GunPip ??
                                        new CoffinGunPipSettings();
            float uiScale = Mathf.Max(1f, Screen.height / 1080f) *
                            1f;
            float opacity = settings.Opacity *
                            Mathf.Clamp01(pip.Opacity);
            Color sightColor = pip.BoresightColor;
            sightColor.a *= opacity;
            Color pipperBase = pip.PipperColor;
            pipperBase.a *= opacity;
            Color lineColor = pip.LineColor;
            lineColor.a *= opacity;

            float boresightSize = Mathf.Clamp(
                pip.BoresightSize,
                0.2f,
                3f) * 10f * uiScale;
            float boresightThickness = Mathf.Clamp(
                pip.BoresightThickness * uiScale,
                1f,
                boresightSize * 0.2f);
            CoffinHudRenderer.DrawPipShape(
                boresight,
                pip.BoresightShape,
                boresightSize,
                boresightThickness,
                pip.BoresightGap,
                sightColor);
            _font.DrawCentered(
                "GUN",
                boresight.x,
                boresight.y + glyph * 0.9f,
                glyph * 0.42f,
                WithAlpha(sightColor, 0.7f),
                pixel);

            Unit target = GetSelectedTarget(aircraft, settings);
            if (target == null || target.transform == null)
            {
                return;
            }

            if (!IsTargetPositionAccurate(aircraft, target))
            {
                return;
            }

            Vector2 targetScreen;
            if (!TryProjectScreen(
                    camera,
                    target.transform.position,
                    height,
                    out targetScreen))
            {
                return;
            }

            Vector3 aimPosition = target.transform.position;
            bool hasAim = false;
            try
            {
                ControlsFilter filter = aircraft.GetControlsFilter();
                if (filter != null)
                {
                    GlobalPosition? aimPoint;
                    GlobalPosition? impactPoint;
                    filter.GetAim(
                        target,
                        out aimPoint,
                        out impactPoint);
                    if (aimPoint.HasValue)
                    {
                        aimPosition = aimPoint.Value.ToLocalPosition();
                        hasAim = true;
                    }
                }
            }
            catch
            {
                hasAim = false;
            }

            if (!hasAim)
            {
                return;
            }

            Vector2 leadScreen;
            if (!TryProjectScreen(
                    camera,
                    aimPosition,
                    height,
                    out leadScreen))
            {
                return;
            }

            CoffinGunSightMode mode = PlayerSettings.lagPip
                ? CoffinGunSightMode.Trail
                : CoffinGunSightMode.Lead;

            Vector2 pipper = mode == CoffinGunSightMode.Trail
                ? targetScreen + (boresight - leadScreen)
                : leadScreen;
            pipper += new Vector2(offsetX, offsetY);
            float targetRange = Vector3.Distance(
                aircraft.transform.position,
                target.transform.position);
            float maxRange = float.MaxValue;
            TargetRequirements requirements =
                station.WeaponInfo.targetRequirements;
            if (requirements.maxRange > 0f)
            {
                maxRange = requirements.maxRange;
            }

            bool inRange = targetRange <= maxRange;
            float shootRange = requirements.maxRange > 0f
                ? requirements.maxRange * 0.75f
                : maxRange;
            bool withinShootRange = targetRange <= shootRange;
            float snap = Mathf.Max(2f, pip.SnapPixels * uiScale);
            Vector2 targetHud = targetScreen +
                                new Vector2(offsetX, offsetY);
            float targetRadius = ComputeTargetScreenRadius(
                camera,
                target,
                height);
            bool overTarget = (pipper - targetHud).magnitude <=
                              Mathf.Max(targetRadius, snap);
            bool aligned = withinShootRange && overTarget;
            Color pipperColor = aligned
                ? pip.ShootColor
                : pipperBase;
            pipperColor.a *= opacity;

            Vector2 lineStart = mode == CoffinGunSightMode.Trail
                ? targetScreen + new Vector2(offsetX, offsetY)
                : boresight;
            if (pip.ShowLine &&
                (pipper - lineStart).magnitude > 14f)
            {
                DrawLine(
                    lineStart.x,
                    lineStart.y,
                    pipper.x,
                    pipper.y,
                    Mathf.Max(1f, pip.LineThickness * uiScale),
                    lineColor);
            }

            float pipperSize = Mathf.Clamp(
                pip.PipperSize,
                0.2f,
                3f) * 9f * uiScale;
            float pipperThickness = Mathf.Clamp(
                pip.PipperThickness * uiScale,
                1f,
                pipperSize * 0.2f);
            CoffinHudRenderer.DrawPipShape(
                pipper,
                pip.PipperShape,
                pipperSize,
                pipperThickness,
                pip.BoresightGap,
                pipperColor);

            if (aligned)
            {
                _font.DrawCentered(
                    "SHOOT",
                    pipper.x,
                    pipper.y + pip.PipperSize * 10f * uiScale,
                    glyph * 0.55f,
                    pip.ShootColor,
                    pixel);
            }
            else if (!inRange)
            {
                _font.DrawCentered(
                    "OUT OF RANGE",
                    pipper.x,
                    pipper.y + pip.PipperSize * 10f * uiScale,
                    glyph * 0.5f,
                    WithAlpha(pipperColor, 0.75f),
                    pixel);
            }
        }

        private static Unit GetSelectedTarget(
            Aircraft aircraft,
            ReferenceHudSettings settings)
        {
            if (settings == null)
            {
                return null;
            }

            try
            {
                if (aircraft != null &&
                    aircraft.weaponManager != null)
                {
                    List<Unit> targets =
                        aircraft.weaponManager.GetTargetList();
                    if (targets != null && targets.Count > 0 &&
                        targets[0] != null)
                    {
                        return targets[0];
                    }
                }
            }
            catch
            {
                // Fall through to the stored target.
            }

            if (settings.Target != null)
            {
                return settings.Target;
            }

            if (settings.Contacts != null)
            {
                for (int i = 0; i < settings.Contacts.Count; i++)
                {
                    HudTargetContact contact = settings.Contacts[i];
                    if (contact != null &&
                        contact.IsLocked &&
                        contact.Unit != null)
                    {
                        return contact.Unit;
                    }
                }
            }

            return null;
        }

        private static bool IsTargetPositionAccurate(
            Aircraft aircraft,
            Unit target)
        {
            if (aircraft == null || target == null)
            {
                return false;
            }

            try
            {
                if (aircraft.NetworkHQ == null)
                {
                    return true;
                }

                return aircraft.NetworkHQ.IsTargetPositionAccurate(
                    target,
                    10f);
            }
            catch
            {
                return true;
            }
        }

        private static bool TryProjectScreen(
            Camera camera,
            Vector3 world,
            float height,
            out Vector2 screen)
        {
            screen = Vector2.zero;
            if (camera == null)
            {
                return false;
            }

            Vector3 point = camera.WorldToScreenPoint(world);
            if (point.z <= 0.01f)
            {
                return false;
            }

            screen = new Vector2(point.x, height - point.y);
            return true;
        }

        private static float ComputeTargetScreenRadius(
            Camera camera,
            Unit target,
            float height)
        {
            if (camera == null || target == null)
            {
                return 8f;
            }

            Vector3 delta = target.transform.position -
                            camera.transform.position;
            float depth = Vector3.Dot(
                delta,
                camera.transform.forward);
            if (depth <= 0.1f)
            {
                return 8f;
            }

            float halfFovTan = Mathf.Tan(
                camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float pixelsPerUnit = (height * 0.5f) /
                                  Mathf.Max(
                                      0.01f,
                                      depth * halfFovTan);
            float radius = Mathf.Max(0.01f, target.maxRadius) *
                           pixelsPerUnit;
            return Mathf.Clamp(radius, 8f, 160f);
        }

        private void DrawTargetMarkers(
            Aircraft aircraft,
            Camera camera,
            ReferenceHudSettings settings,
            float width,
            float height,
            float glyph,
            bool pixel,
            float offsetX,
            float offsetY)
        {
            IReadOnlyList<HudTargetContact> contacts = settings.Contacts;
            CoffinMarkerSettings markers = settings.Markers;
            if (contacts == null ||
                markers == null ||
                contacts.Count == 0)
            {
                _markerDrawnIds.Clear();
                return;
            }

            bool information =
                settings.Density == ReferenceHudDensity.Information;
            float baseSize = Mathf.Clamp(
                height * 0.028f,
                13f,
                42f) * Mathf.Clamp(markers.Size, 0.4f, 2.5f) *
                1f;
            int maxMarkers = Mathf.Clamp(settings.MaxMarkers, 1, 64);

            _markerCandidates.Clear();
            for (int i = 0; i < contacts.Count; i++)
            {
                HudTargetContact contact = contacts[i];
                if (contact == null ||
                    contact.Unit == null ||
                    contact.Unit.disabled)
                {
                    continue;
                }

                if (contact.IsGround && !markers.ShowGround)
                {
                    continue;
                }

                if (contact.IsFriendly && !markers.ShowFriendly)
                {
                    continue;
                }

                if (!information &&
                    !contact.IsLocked &&
                    (contact.IsFriendly || contact.IsGround))
                {
                    continue;
                }

                Vector3 screenPoint = camera.WorldToScreenPoint(
                    contact.Position);
                if (screenPoint.z <= 0.01f ||
                    screenPoint.x < -MarkerCullMargin ||
                    screenPoint.x > width + MarkerCullMargin ||
                    screenPoint.y < -MarkerCullMargin ||
                    screenPoint.y > height + MarkerCullMargin)
                {
                    continue;
                }

                _markerCandidates.Add(contact);
            }

            if (_markerCandidates.Count == 0)
            {
                _markerDrawnIds.Clear();
                return;
            }

            _markerDrawList.Clear();
            if (_markerCandidates.Count <= maxMarkers)
            {
                _markerDrawList.AddRange(_markerCandidates);
            }
            else
            {
                // Keep the previous frame's marker slots so contacts do not
                // churn at the cap boundary. Locked targets always keep a
                // slot, and fresh candidates fill whatever remains.
                _markerSelectedIds.Clear();
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int i = 0; i < _markerCandidates.Count; i++)
                    {
                        if (_markerDrawList.Count >= maxMarkers)
                        {
                            break;
                        }

                        HudTargetContact contact = _markerCandidates[i];
                        bool take;
                        if (pass == 0)
                        {
                            take = contact.IsLocked;
                        }
                        else if (pass == 1)
                        {
                            take = !contact.IsStale &&
                                   _markerDrawnIds.Contains(contact.Id);
                        }
                        else
                        {
                            take = true;
                        }

                        if (!take ||
                            !_markerSelectedIds.Add(contact.Id))
                        {
                            continue;
                        }

                        _markerDrawList.Add(contact);
                    }
                }
            }

            _markerDrawnIds.Clear();
            for (int i = 0; i < _markerDrawList.Count; i++)
            {
                _markerDrawnIds.Add(_markerDrawList[i].Id);
            }

            for (int i = 0; i < _markerDrawList.Count; i++)
            {
                HudTargetContact contact = _markerDrawList[i];
                Vector3 screenPoint = camera.WorldToScreenPoint(
                    contact.Position);
                float x = screenPoint.x + offsetX;
                float y = height - screenPoint.y + offsetY;
                CoffinMarkerShape shape;
                Color markerColor;
                if (contact.IsLocked)
                {
                    shape = markers.LockedShape;
                    markerColor = markers.LockedColor;
                }
                else if (contact.IsFriendly)
                {
                    shape = contact.IsAircraft
                        ? markers.FriendlyAirShape
                        : markers.FriendlyGroundShape;
                    markerColor = markers.FriendlyColor;
                }
                else if (contact.IsAircraft)
                {
                    shape = markers.EnemyShape;
                    markerColor = markers.Color;
                }
                else
                {
                    shape = markers.EnemyGroundShape;
                    markerColor = markers.EnemyGroundColor;
                }

                markerColor.a *=
                    Mathf.Clamp01(markers.Opacity) *
                    Mathf.Clamp01(settings.Opacity);
                if (contact.IsStale)
                {
                    markerColor.a *= contact.StaleAlpha;
                }

                float size = baseSize *
                             (contact.IsLocked ? 1.12f : 1f);
                CoffinMarkerRenderer.DrawMarker(
                    new Vector2(x, y),
                    size,
                    shape,
                    markerColor,
                    Mathf.Max(1f, markers.Thickness) *
                    (contact.IsLocked ? 1.12f : 1f),
                    markers.Gap);

                if (information)
                {
                    DrawMarkerLabelBlock(
                        contact,
                        markers,
                        x,
                        y,
                        size,
                        glyph,
                        markerColor,
                        pixel,
                        width);
                }

                if (information &&
                    contact.IsLocked &&
                    markers.ShowLockedLabel)
                {
                    DrawLockedLabel(
                        x,
                        y,
                        size,
                        glyph,
                        markerColor,
                        pixel);
                }
            }
        }

        private void DrawMarkerLabelBlock(
            HudTargetContact contact,
            CoffinMarkerSettings markers,
            float x,
            float y,
            float size,
            float glyph,
            Color color,
            bool pixel,
            float width)
        {
            string name = markers.ShowName
                ? (contact.Name ?? string.Empty)
                : string.Empty;
            string type = contact.Type ?? string.Empty;
            bool showType = markers.ShowType || contact.IsGround;
            if (!showType)
            {
                type = string.Empty;
            }

            if (contact.IsGround &&
                string.Equals(
                    name,
                    type,
                    StringComparison.OrdinalIgnoreCase))
            {
                string combined = !string.IsNullOrEmpty(name)
                    ? name
                    : type;
                int split = combined.LastIndexOf(' ');
                if (split > 0 && split < combined.Length - 1)
                {
                    name = combined.Substring(0, split).Trim();
                    type = combined.Substring(split + 1).Trim();
                }
            }

            if (!string.IsNullOrEmpty(name) &&
                string.Equals(
                    name,
                    type,
                    StringComparison.OrdinalIgnoreCase))
            {
                type = string.Empty;
            }

            string range = markers.ShowRange
                ? UnitConverter.DistanceReading(contact.Range)
                : string.Empty;
            if (string.IsNullOrEmpty(name) &&
                string.IsNullOrEmpty(type) &&
                string.IsNullOrEmpty(range))
            {
                return;
            }

            float nameGlyph = pixel ? glyph * 0.50f : glyph * 0.60f;
            float typeGlyph = pixel ? glyph * 0.44f : glyph * 0.52f;
            float rangeGlyph = pixel ? glyph * 0.40f : glyph * 0.46f;
            float nameWidth = _font.Measure(name, nameGlyph, pixel);
            float typeWidth = _font.Measure(type, typeGlyph, pixel);
            float rangeWidth = _font.Measure(range, rangeGlyph, pixel);
            float blockWidth = Mathf.Max(
                nameWidth,
                Mathf.Max(typeWidth, rangeWidth));
            if (blockWidth <= 0.1f)
            {
                return;
            }

            float nameLine = string.IsNullOrEmpty(name)
                ? 0f
                : nameGlyph * 1.06f;
            float typeLine = string.IsNullOrEmpty(type)
                ? 0f
                : typeGlyph * 1.06f;
            float rangeLine = string.IsNullOrEmpty(range)
                ? 0f
                : rangeGlyph * 1.06f;
            float blockHeight = nameLine + typeLine + rangeLine;
            if (blockHeight <= 0.1f)
            {
                return;
            }

            float left = x + size * 0.68f;
            if (left + blockWidth > width - 16f)
            {
                left = x - size * 0.68f - blockWidth;
            }

            float top = Mathf.Clamp(
                y - blockHeight * 0.5f,
                8f,
                Screen.height - blockHeight - 8f);
            Rect blockRect = new Rect(
                left - 2f,
                top - 2f,
                blockWidth + 4f,
                blockHeight + 4f);
            if (OverlapsMarkerLabel(blockRect))
            {
                return;
            }

            float lineY = top;
            if (!string.IsNullOrEmpty(name))
            {
                _font.Draw(
                    name,
                    left,
                    lineY,
                    nameGlyph,
                    color,
                    pixel);
                lineY += nameLine;
            }

            if (!string.IsNullOrEmpty(type))
            {
                _font.Draw(
                    type,
                    left,
                    lineY,
                    typeGlyph,
                    WithAlpha(color, 0.82f),
                    pixel);
                lineY += typeLine;
            }

            if (!string.IsNullOrEmpty(range))
            {
                _font.Draw(
                    range,
                    left,
                    lineY,
                    rangeGlyph,
                    WithAlpha(color, 0.68f),
                    pixel);
            }

            _markerLabels.Add(blockRect);
        }

        private void DrawLockedLabel(
            float x,
            float y,
            float size,
            float glyph,
            Color color,
            bool pixel)
        {
            string text = "LOCKED";
            float labelGlyph = glyph * 0.56f;
            float labelWidth = _font.Measure(text, labelGlyph, pixel);
            float ly = y + size * 0.66f;
            Rect rect = new Rect(
                x - labelWidth * 0.5f,
                ly,
                labelWidth + 2f,
                labelGlyph * 1.15f);
            if (OverlapsMarkerLabel(rect))
            {
                return;
            }

            _font.DrawCentered(
                text,
                x,
                ly,
                labelGlyph,
                WithAlpha(color, 0.8f),
                pixel);
            _markerLabels.Add(rect);
        }

        private bool OverlapsMarkerLabel(Rect rect)
        {
            for (int i = 0; i < _markerLabels.Count; i++)
            {
                if (_markerLabels[i].Overlaps(rect))
                {
                    return true;
                }
            }

            return false;
        }

        private void UpdateTargetInfo(
            Aircraft aircraft,
            ReferenceHudSettings settings)
        {
            ReferenceHudTargetInfo info = new ReferenceHudTargetInfo();
            Unit target = GetSelectedTarget(aircraft, settings);

            if (target != null && target.transform != null)
            {
                info.HasTarget = true;
                info.Name = target.definition != null
                    ? target.definition.unitName
                    : target.unitName;
                info.Type = info.Name;
                info.IsLocked = true;
                Vector3 delta = target.transform.position -
                                aircraft.transform.position;
                info.Range = delta.magnitude;
                if (info.Range > 0.01f)
                {
                    info.Bearing = NormalizeHeading(
                        Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg);
                    Vector3 ownVelocity = aircraft.rb != null
                        ? aircraft.rb.velocity
                        : Vector3.zero;
                    Vector3 targetVelocity = target.rb != null
                        ? target.rb.velocity
                        : Vector3.zero;
                    info.Closure = Vector3.Dot(
                        ownVelocity - targetVelocity,
                        delta / info.Range);
                    if (info.Closure > 0.5f)
                    {
                        info.HasTtg = true;
                        info.Ttg = info.Range / info.Closure;
                        info.Eta = DateTime.Now.AddSeconds(info.Ttg);
                    }
                }
            }

            _targetInfo = info;
        }

        private static string FormatTtg(ReferenceHudTargetInfo info)
        {
            if (info == null || !info.HasTtg)
            {
                return "--:--";
            }

            int totalSeconds = Mathf.Max(
                0,
                Mathf.RoundToInt(info.Ttg));
            int hours = totalSeconds / 3600;
            int minutes = totalSeconds % 3600 / 60;
            int seconds = totalSeconds % 60;
            return hours > 0
                ? hours.ToString("0") + ":" +
                  minutes.ToString("00") + ":" +
                  seconds.ToString("00")
                : minutes.ToString("00") + ":" +
                  seconds.ToString("00");
        }

        private static string FormatEta(ReferenceHudTargetInfo info)
        {
            return info != null && info.HasTtg
                ? info.Eta.ToString("HH:mm:ss")
                : "--:--:--";
        }

        private static string FormatVerticalSpeed(Aircraft aircraft)
        {
            Rigidbody body = aircraft.cockpit != null &&
                             aircraft.cockpit.rb != null
                ? aircraft.cockpit.rb
                : aircraft.rb;
            return UnitConverter.ClimbRateReading(
                body != null ? body.velocity.y : 0f);
        }

        private static void AppendLine(StringBuilder builder, string text)
        {
            if (builder.Length > 0)
            {
                builder.Append('\n');
            }

            builder.Append(text);
        }

        private void AppendLine(string text)
        {
            AppendLine(_builder, text);
        }

        private static float NormalizeHeading(float heading)
        {
            heading %= 360f;
            return heading < 0f ? heading + 360f : heading;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }

        private static void DrawBracketBox(
            Rect rect,
            Color color,
            float thickness)
        {
            float arm = Mathf.Min(
                Mathf.Min(rect.width, rect.height) * 0.4f,
                12f);
            DrawLine(
                rect.xMin,
                rect.yMin,
                rect.xMin + arm,
                rect.yMin,
                thickness,
                color);
            DrawLine(
                rect.xMin,
                rect.yMin,
                rect.xMin,
                rect.yMin + arm,
                thickness,
                color);
            DrawLine(
                rect.xMax - arm,
                rect.yMin,
                rect.xMax,
                rect.yMin,
                thickness,
                color);
            DrawLine(
                rect.xMax,
                rect.yMin,
                rect.xMax,
                rect.yMin + arm,
                thickness,
                color);
            DrawLine(
                rect.xMin,
                rect.yMax,
                rect.xMin + arm,
                rect.yMax,
                thickness,
                color);
            DrawLine(
                rect.xMin,
                rect.yMax - arm,
                rect.xMin,
                rect.yMax,
                thickness,
                color);
            DrawLine(
                rect.xMax - arm,
                rect.yMax,
                rect.xMax,
                rect.yMax,
                thickness,
                color);
            DrawLine(
                rect.xMax,
                rect.yMax - arm,
                rect.xMax,
                rect.yMax,
                thickness,
                color);
        }

        private static void DrawCircle(
            float x,
            float y,
            float radius,
            Color color,
            float thickness,
            int segments)
        {
            float previousX = x + radius;
            float previousY = y;
            for (int i = 1; i <= segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                float nextX = x + Mathf.Cos(angle) * radius;
                float nextY = y + Mathf.Sin(angle) * radius;
                DrawLine(
                    previousX,
                    previousY,
                    nextX,
                    nextY,
                    thickness,
                    color);
                previousX = nextX;
                previousY = nextY;
            }
        }

        private static void DrawDashedLine(
            float x1,
            float y1,
            float x2,
            float y2,
            float thickness,
            Color color,
            float dash,
            float gap)
        {
            float dx = x2 - x1;
            float dy = y2 - y1;
            float length = Mathf.Sqrt(dx * dx + dy * dy);
            if (length <= 0.01f)
            {
                return;
            }

            dash = Mathf.Max(2f, dash);
            gap = Mathf.Max(2f, gap);
            float stepX = dx / length;
            float stepY = dy / length;
            float cursor = 0f;
            while (cursor < length)
            {
                float end = Mathf.Min(cursor + dash, length);
                DrawLine(
                    x1 + stepX * cursor,
                    y1 + stepY * cursor,
                    x1 + stepX * end,
                    y1 + stepY * end,
                    thickness,
                    color);
                cursor += dash + gap;
            }
        }

        private static void DrawLine(
            float x1,
            float y1,
            float x2,
            float y2,
            float thickness,
            Color color)
        {
            float dx = x2 - x1;
            float dy = y2 - y1;
            float length = Mathf.Sqrt(dx * dx + dy * dy);
            if (length <= 0.01f)
            {
                return;
            }

            Texture2D texture = EnsureLineTexture();
            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            GUI.color = color;
            float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(angle, new Vector2(x1, y1));
            GUI.DrawTexture(
                new Rect(
                    x1,
                    y1 - thickness * 0.5f,
                    length,
                    Mathf.Max(1f, thickness)),
                texture);
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        private static Texture2D EnsureLineTexture()
        {
            if (_lineTexture != null)
            {
                return _lineTexture;
            }

            const int height = 8;
            Texture2D texture = new Texture2D(
                1,
                height,
                TextureFormat.RGBA32,
                false)
            {
                name = "SeeThroughAirframeHudLine",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            for (int i = 0; i < height; i++)
            {
                float t = (i + 0.5f) / height;
                float distance = Mathf.Abs(t - 0.5f) * 2f;
                float alpha = 1f - Mathf.SmoothStep(0.72f, 1f, distance);
                texture.SetPixel(0, i, new Color(1f, 1f, 1f, alpha));
            }

            texture.Apply(false, true);
            _lineTexture = texture;
            return _lineTexture;
        }
    }
}
