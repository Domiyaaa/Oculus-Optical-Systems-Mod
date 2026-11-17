using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class CoffinGunPipSettings
    {
        public CoffinGunSightMode Mode = CoffinGunSightMode.GameSetting;
        public CoffinPipShape BoresightShape = CoffinPipShape.Cross;
        public float BoresightSize = 1f;
        public float BoresightThickness = 1.5f;
        public float BoresightGap = 0.45f;
        public Color BoresightColor = new Color(0.35f, 1f, 0.52f, 1f);
        public CoffinPipShape PipperShape = CoffinPipShape.Ring;
        public float PipperSize = 1f;
        public float PipperThickness = 1.5f;
        public Color PipperColor = new Color(0.35f, 1f, 0.52f, 1f);
        public bool ShowLine = true;
        public float LineThickness = 1.2f;
        public Color LineColor = new Color(0.35f, 1f, 0.52f, 0.55f);
        public float SnapPixels = 18f;
        public Color ShootColor = new Color(1f, 0.82f, 0.22f, 1f);
        public float Opacity = 1f;
    }

    internal sealed class CoffinHudSettings
    {
        public Color Color = new Color(0.35f, 1f, 0.52f, 1f);
        public float Opacity = 1f;
        public float Scale = 1f;
        public float GaugeSize = 1f;
        public float Spacing = 1f;
        public PodUnits Units = PodUnits.Imperial;
        public bool ShowSpeedGauge = true;
        public bool ShowAltitudeGauge = true;
        public bool ShowIasBuffet = true;
        public float IasBuffetStrength = 1f;
        public bool ShowGunSight = true;
        public bool ShowNotchIndicator = true;
        public CoffinGunPipSettings GunPip = new CoffinGunPipSettings();
        public bool ShowTargets = true;
        public bool ShowStatus = false;
        public bool ShowCornerBrackets = true;
        public int MaxTargets = 32;
        public int MaxAirMarkers = 18;
        public int MaxGroundMarkers = 28;
        public int MaxFriendlyMarkers = 18;
        public float LeftInset;
        public float RightInset;
        public Rect ProjectionRect = new Rect(0f, 0f, 1f, 1f);
        public CoffinMarkerSettings Markers;
        public CoffinEnvelopeSettings Envelope = new CoffinEnvelopeSettings();
        public bool NukeDistortion;
        public float NukeStrength;
        public float NukeTime;
        public float NukeSeed;
    }

    // COFFIN's independent overlay. The game CombatHUD remains the visual
    // base for the pitch ladder, horizon, FPM, heading, weapons, and
    // countermeasures; this renderer only adds the circular performance
    // gauges, COFFIN target markers, and the NEZ/SHOOT cue.
    internal sealed class CoffinHudRenderer : IDisposable
    {
        private readonly Action<string> _log;
        private readonly PodHudFont _font = new PodHudFont();
        private readonly List<Rect> _labelRects = new List<Rect>();
        private Rect _projectionRect = new Rect(0f, 0f, 1f, 1f);
        private Aircraft _speedAircraft;
        private float _displayedSpeedMeters = -1f;
        private float _lastDrawTime;
        private bool _fontRequested;

        public float LastDrawMs { get; private set; }

        public CoffinHudRenderer(Action<string> log)
        {
            _log = log;
        }

        public void Dispose()
        {
            _font.Dispose();
        }

        public void Draw(
            Aircraft aircraft,
            Camera projectionCamera,
            SeeThroughMode mode,
            CoffinHudSettings settings,
            float opacity,
            IReadOnlyList<HudTargetContact> contacts,
            IReadOnlyList<CoffinHitmark> hitmarks,
            IReadOnlyList<CoffinNotch> notches)
        {
            if (aircraft == null ||
                projectionCamera == null ||
                settings == null ||
                opacity <= 0.001f)
            {
                return;
            }

            if (Event.current != null &&
                Event.current.type != EventType.Repaint)
            {
                return;
            }

            EnsureFont();
            float started = Time.realtimeSinceStartup;
            Color previousColor = GUI.color;
            int previousDepth = GUI.depth;
            try
            {
                GUI.depth = -20;
                DrawInternal(
                    aircraft,
                    projectionCamera,
                    mode,
                    settings,
                    Mathf.Clamp01(opacity),
                    contacts,
                    hitmarks,
                    notches);
            }
            catch (Exception exception)
            {
                _log?.Invoke(
                    "AR Canopy HUD draw failed: " + exception.Message);
            }
            finally
            {
                GUI.color = previousColor;
                GUI.depth = previousDepth;
                LastDrawMs =
                    (Time.realtimeSinceStartup - started) * 1000f;
            }
        }

        private void EnsureFont()
        {
            if (_fontRequested)
            {
                return;
            }

            _fontRequested = true;
            _font.EnsureLoaded(_log);
        }

        private void DrawInternal(
            Aircraft aircraft,
            Camera camera,
            SeeThroughMode mode,
            CoffinHudSettings settings,
            float opacity,
            IReadOnlyList<HudTargetContact> contacts,
            IReadOnlyList<CoffinHitmark> hitmarks,
            IReadOnlyList<CoffinNotch> notches)
        {
            float width = Mathf.Max(1f, Screen.width);
            float height = Mathf.Max(1f, Screen.height);
            _projectionRect = settings.ProjectionRect.width > 1f &&
                              settings.ProjectionRect.height > 1f
                ? settings.ProjectionRect
                : new Rect(0f, 0f, width, height);
            float scale = Mathf.Max(0.5f, settings.Scale);
            float spacing = Mathf.Clamp(settings.Spacing, 0.7f, 1.5f);
            float font = Mathf.Clamp(height * 0.021f, 11f, 26f) * scale;
            float margin = Mathf.Max(14f, height * 0.032f) * spacing;

            Color color = settings.Color;
            color.a *= opacity;
            Color dim = color;
            dim.a *= 0.55f;

            Transform transform = aircraft.transform;
            Vector3 velocity = aircraft.rb != null
                ? aircraft.rb.velocity
                : Vector3.zero;
            float speedMeters = aircraft.speed;
            float displayedSpeedMeters = UpdateDisplayedSpeed(
                aircraft,
                settings);
            float altitudeMeters = Mathf.Max(0f, transform.position.y);
            float mach = speedMeters /
                         Mathf.Max(SpeedOfSound(altitudeMeters), 1f);
            bool imperial = settings.Units == PodUnits.Imperial;

            if (settings.ShowCornerBrackets)
            {
                DrawCornerBrackets(width, height, margin, dim);
            }

            int targetCount = 0;
            if (settings.ShowTargets && contacts != null)
            {
                targetCount = DrawTargets(
                    aircraft,
                    camera,
                    settings,
                    contacts,
                    font,
                    opacity);
            }

            DrawHitmarkers(
                camera,
                settings,
                hitmarks,
                opacity);
            DrawGunSight(
                aircraft,
                camera,
                settings,
                contacts,
                font,
                color,
                dim,
                opacity);
            DrawNotches(
                aircraft,
                camera,
                settings,
                notches,
                font,
                opacity);

            float gaugeRadius = Mathf.Clamp(
                height * 0.084f,
                42f,
                112f) * Mathf.Clamp(
                settings.GaugeSize,
                0.6f,
                1.6f) * scale;
            float gaugeY = height * 0.52f;
            float gaugeGap = height * 0.026f * spacing;
            float leftX = margin + gaugeRadius + gaugeGap +
                          Mathf.Max(0f, settings.LeftInset);
            float rightX = width - margin - gaugeRadius - gaugeGap -
                           Mathf.Max(0f, settings.RightInset);

            if (settings.ShowSpeedGauge)
            {
                DrawSpeedGauge(
                    leftX,
                    gaugeY,
                    gaugeRadius,
                    displayedSpeedMeters,
                    aircraft.gForce,
                    mach,
                    imperial,
                    font,
                    color,
                    dim);
            }

            if (settings.ShowAltitudeGauge)
            {
                DrawAltitudeGauge(
                    rightX,
                    gaugeY,
                    gaugeRadius,
                    altitudeMeters,
                    aircraft.radarAlt,
                    velocity.y,
                    imperial,
                    font,
                    color,
                    dim);
            }

            if (!settings.ShowStatus)
            {
                return;
            }

            string modeName = ModeNames.DisplayName(mode);
            DrawTextRight(
                modeName,
                width - margin,
                margin,
                font * 0.95f,
                color);
            DrawTextRight(
                "AR CANOPY",
                width - margin,
                margin + font * 1.15f,
                font * 0.78f,
                dim);

            string aircraftName = !string.IsNullOrEmpty(aircraft.unitName)
                ? aircraft.unitName
                : (!string.IsNullOrEmpty(aircraft.UniqueName)
                    ? aircraft.UniqueName
                    : "AIRCRAFT");
            DrawText(
                aircraftName.ToUpperInvariant(),
                margin,
                margin,
                font * 0.78f,
                dim);

            DrawTextRight(
                "TGT " + targetCount,
                width - margin,
                height - margin - font * 1.1f,
                font * 0.75f,
                dim);
        }

        private void DrawCornerBrackets(
            float width,
            float height,
            float margin,
            Color color)
        {
            float length = Mathf.Max(14f, height * 0.028f);
            float thickness = Mathf.Max(1f, height * 0.0018f);
            DrawLine(new Rect(0f, margin, length, thickness), color);
            DrawLine(new Rect(margin, 0f, thickness, length), color);
            DrawLine(
                new Rect(width - length, margin, length, thickness),
                color);
            DrawLine(
                new Rect(width - margin - thickness, 0f, thickness, length),
                color);
            DrawLine(
                new Rect(0f, height - margin - thickness, length, thickness),
                color);
            DrawLine(
                new Rect(margin, height - length, thickness, length),
                color);
            DrawLine(
                new Rect(
                    width - length,
                    height - margin - thickness,
                    length,
                    thickness),
                color);
            DrawLine(
                new Rect(
                    width - margin - thickness,
                    height - length,
                    thickness,
                    length),
                color);
        }

        private void DrawSpeedGauge(
            float centerX,
            float centerY,
            float radius,
            float speedMeters,
            float gForce,
            float mach,
            bool imperial,
            float font,
            Color color,
            Color dim)
        {
            float speed = speedMeters * (imperial ? 1.94384f : 3.6f);
            string unit = imperial ? "KT" : "KMH";
            float fraction = Mathf.Clamp01(speed / (imperial ? 1200f : 2200f));
            DrawGaugeRing(centerX, centerY, radius, fraction, color, dim);

            DrawTextCentered(
                Mathf.RoundToInt(speed).ToString("0"),
                centerX,
                centerY - font * 1.35f,
                font * 1.18f,
                color);
            DrawTextCentered(
                unit,
                centerX,
                centerY + font * 0.2f,
                font * 0.6f,
                dim);
            DrawTextCentered(
                "IAS",
                centerX,
                centerY - radius - font * 1.2f,
                font * 0.72f,
                dim);

            float detailY = centerY + radius * 0.44f;
            DrawTextCentered(
                "M " + mach.ToString("0.00"),
                centerX,
                detailY,
                font * 0.68f,
                color);
            DrawTextCentered(
                "G " + gForce.ToString("0.0"),
                centerX,
                detailY + font * 0.92f,
                font * 0.68f,
                color);
        }

        private void DrawAltitudeGauge(
            float centerX,
            float centerY,
            float radius,
            float altitudeMeters,
            float radarAltitudeMeters,
            float verticalSpeedMeters,
            bool imperial,
            float font,
            Color color,
            Color dim)
        {
            float altitude = altitudeMeters * (imperial ? 3.28084f : 1f);
            float radarAltitude = radarAltitudeMeters * (imperial ? 3.28084f : 1f);
            float verticalSpeed = verticalSpeedMeters * (imperial ? 196.85f : 60f);
            string unit = imperial ? "FT" : "M";
            float fraction = Mathf.Clamp01(
                altitude / (imperial ? 60000f : 18000f));
            DrawGaugeRing(centerX, centerY, radius, fraction, color, dim);

            DrawTextCentered(
                Mathf.RoundToInt(altitude).ToString("0"),
                centerX,
                centerY - font * 1.35f,
                font * 1.02f,
                color);
            DrawTextCentered(
                unit,
                centerX,
                centerY + font * 0.2f,
                font * 0.6f,
                dim);
            DrawTextCentered(
                "ALT",
                centerX,
                centerY - radius - font * 1.2f,
                font * 0.72f,
                dim);

            float detailY = centerY + radius * 0.44f;
            DrawTextCentered(
                "R " + Mathf.Max(0, Mathf.RoundToInt(radarAltitude))
                    .ToString("0"),
                centerX,
                detailY,
                font * 0.62f,
                color);
            DrawTextCentered(
                "VS " + FormatSigned(verticalSpeed),
                centerX,
                detailY + font * 0.9f,
                font * 0.62f,
                color);
        }

        private void DrawGaugeRing(
            float centerX,
            float centerY,
            float radius,
            float fraction,
            Color color,
            Color dim)
        {
            Vector2 center = new Vector2(centerX, centerY);
            DrawCircle(center, radius, 40, 1.4f, dim);
            DrawCircle(center, radius * 0.64f, 28, 1.1f, dim);
            for (int i = 0; i < 36; i++)
            {
                float angle = -90f + i * 10f;
                float radians = angle * Mathf.Deg2Rad;
                float inner = radius * (i % 3 == 0 ? 0.86f : 0.91f);
                float outer = radius * 0.98f;
                Vector2 direction = new Vector2(
                    Mathf.Cos(radians),
                    Mathf.Sin(radians));
                DrawLine(
                    center + direction * inner,
                    center + direction * outer,
                    i % 3 == 0 ? 2.2f : 1.2f,
                    i % 3 == 0 ? color : dim);
            }

            float arcLength = Mathf.Clamp01(fraction) * 360f;
            if (arcLength > 1f)
            {
                DrawArc(
                    center,
                    radius * 1.04f,
                    -90f,
                    -90f + arcLength,
                    28,
                    2.5f,
                    color);
            }

            Vector2 pointer = center + new Vector2(0f, -radius * 0.74f);
            DrawLine(
                pointer,
                pointer + new Vector2(-6f, -10f),
                2f,
                color);
            DrawLine(
                pointer,
                pointer + new Vector2(6f, -10f),
                2f,
                color);
        }

        private float UpdateDisplayedSpeed(
            Aircraft aircraft,
            CoffinHudSettings settings)
        {
            float actual = aircraft.speed;
            float now = Time.unscaledTime;
            if (_speedAircraft != aircraft ||
                _displayedSpeedMeters < 0f ||
                now - _lastDrawTime > 1f)
            {
                _displayedSpeedMeters = actual;
            }

            _speedAircraft = aircraft;
            _lastDrawTime = now;
            float dt = Mathf.Clamp(
                Time.unscaledDeltaTime,
                0.001f,
                0.1f);
            float response = actual < _displayedSpeedMeters
                ? 14f
                : 5f;
            _displayedSpeedMeters = Mathf.Lerp(
                _displayedSpeedMeters,
                actual,
                1f - Mathf.Exp(-response * dt));
            if (!settings.ShowIasBuffet)
            {
                return _displayedSpeedMeters;
            }

            float aoa = ComputeAoA(aircraft);
            float buffet = Mathf.Clamp01(
                Mathf.InverseLerp(10f, 28f, Mathf.Abs(aoa)));
            if (buffet <= 0f)
            {
                return _displayedSpeedMeters;
            }

            float strength = Mathf.Clamp(
                settings.IasBuffetStrength,
                0f,
                2f);
            float amplitude = buffet * strength *
                              Mathf.Lerp(1.5f, 9f, buffet);
            float noiseA = Mathf.PerlinNoise(now * 7.3f, 0.37f) - 0.5f;
            float noiseB = Mathf.PerlinNoise(now * 17.1f, 3.11f) - 0.5f;
            float jitter = (noiseA * 0.7f + noiseB * 0.3f) *
                           2f * amplitude;
            return Mathf.Max(0f, _displayedSpeedMeters + jitter);
        }

        private static float ComputeAoA(Aircraft aircraft)
        {
            try
            {
                Transform reference = aircraft.cockpit != null
                    ? aircraft.cockpit.transform
                    : aircraft.transform;
                Rigidbody body = aircraft.cockpit != null &&
                                 aircraft.cockpit.rb != null
                    ? aircraft.cockpit.rb
                    : aircraft.rb;
                if (reference == null || body == null)
                {
                    return 0f;
                }

                Vector3 local = reference.InverseTransformDirection(
                    body.velocity);
                return Mathf.Atan2(local.y, local.z) * -57.29578f;
            }
            catch
            {
                return 0f;
            }
        }

        private void DrawGunSight(
            Aircraft aircraft,
            Camera camera,
            CoffinHudSettings settings,
            IReadOnlyList<HudTargetContact> contacts,
            float font,
            Color color,
            Color dim,
            float opacity)
        {
            if (!settings.ShowGunSight ||
                aircraft == null ||
                camera == null)
            {
                return;
            }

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
                !station.WeaponInfo.gun)
            {
                return;
            }

            Vector3 gunForward = CoffinWeaponEnvelope.GetGunForward(
                aircraft,
                station);
            Vector3 boresightWorld =
                aircraft.transform.position + gunForward * 3000f;
            Vector2 boresight;
            if (!TryProject(camera, boresightWorld, out boresight))
            {
                return;
            }

            CoffinGunPipSettings pip = settings.GunPip ??
                                        new CoffinGunPipSettings();
            float uiScale = Mathf.Max(1f, Screen.height / 1080f);
            Color sightColor = pip.BoresightColor;
            sightColor.a *= opacity * Mathf.Clamp01(pip.Opacity);
            Color pipperBase = pip.PipperColor;
            pipperBase.a *= opacity * Mathf.Clamp01(pip.Opacity);
            Color lineColor = pip.LineColor;
            lineColor.a *= opacity * Mathf.Clamp01(pip.Opacity);
            float boresightSize = Mathf.Max(
                2f,
                pip.BoresightSize * 10f * uiScale);
            DrawPipShape(
                boresight,
                pip.BoresightShape,
                boresightSize,
                Mathf.Max(1f, pip.BoresightThickness * uiScale),
                pip.BoresightGap,
                sightColor);

            HudTargetContact locked = null;
            if (contacts != null)
            {
                for (int i = 0; i < contacts.Count; i++)
                {
                    if (contacts[i] != null && contacts[i].IsLocked)
                    {
                        locked = contacts[i];
                        break;
                    }
                }
            }

            if (locked == null || locked.Unit == null)
            {
                return;
            }

            Vector2 targetScreen;
            if (!TryProject(camera, locked.Position, out targetScreen))
            {
                return;
            }

            Vector3 aimPosition = locked.Position;
            try
            {
                ControlsFilter filter = aircraft.GetControlsFilter();
                if (filter != null)
                {
                    GlobalPosition? aimPoint;
                    GlobalPosition? impactPoint;
                    filter.GetAim(
                        locked.Unit,
                        out aimPoint,
                        out impactPoint);
                    if (aimPoint.HasValue)
                    {
                        aimPosition = aimPoint.Value.ToLocalPosition();
                    }
                }
            }
            catch
            {
                aimPosition = locked.Position;
            }

            Vector2 lead;
            if (!TryProject(camera, aimPosition, out lead))
            {
                return;
            }

            CoffinGunSightMode mode = pip.Mode;
            if (mode == CoffinGunSightMode.GameSetting)
            {
                mode = PlayerSettings.lagPip
                    ? CoffinGunSightMode.Trail
                    : CoffinGunSightMode.Lead;
            }

            Vector2 pipper = mode == CoffinGunSightMode.Trail
                ? targetScreen + (boresight - lead)
                : lead;
            float minRange;
            float nezRange;
            float maxRange;
            bool inRange;
            bool inNez;
            CoffinWeaponEnvelope.Compute(
                aircraft,
                station,
                locked,
                settings.Envelope,
                out minRange,
                out nezRange,
                out maxRange,
                out inRange,
                out inNez);
            bool aligned =
                (pipper - boresight).magnitude <=
                Mathf.Max(2f, pip.SnapPixels * uiScale);
            Color pipperColor = inRange && aligned
                ? pip.ShootColor
                : pipperBase;
            if (inRange && aligned)
            {
                pipperColor.a *= opacity;
            }

            Vector2 lineStart = mode == CoffinGunSightMode.Trail
                ? targetScreen
                : boresight;
            if (pip.ShowLine &&
                (pipper - lineStart).magnitude > 14f)
            {
                DrawLine(
                    lineStart,
                    pipper,
                    Mathf.Max(1f, pip.LineThickness * uiScale),
                    lineColor);
            }

            DrawPipShape(
                pipper,
                pip.PipperShape,
                Mathf.Max(2f, pip.PipperSize * 8f * uiScale),
                Mathf.Max(1f, pip.PipperThickness * uiScale),
                pip.BoresightGap,
                pipperColor);
        }

        public static void DrawPipShape(
            Vector2 center,
            CoffinPipShape shape,
            float size,
            float thickness,
            float gap,
            Color color)
        {
            if (shape == CoffinPipShape.Dot)
            {
                float dot = Mathf.Clamp(size * 0.22f, 1f, 10f);
                Fill(
                    new Rect(
                        center.x - dot,
                        center.y - dot,
                        dot * 2f,
                        dot * 2f),
                    color);
                return;
            }

            if (shape == CoffinPipShape.Ring)
            {
                DrawCircle(center, size, 20, thickness, color);
                return;
            }

            if (shape == CoffinPipShape.Diamond)
            {
                DrawDiamond(center, size, thickness, color);
                return;
            }

            if (shape == CoffinPipShape.CircleDot)
            {
                DrawCircle(center, size, 20, thickness, color);
                Fill(
                    new Rect(
                        center.x - thickness * 1.4f,
                        center.y - thickness * 1.4f,
                        thickness * 2.8f,
                        thickness * 2.8f),
                    color);
                return;
            }

            if (shape == CoffinPipShape.Square)
            {
                DrawLine(
                    center + new Vector2(-size, -size),
                    center + new Vector2(size, -size),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(size, -size),
                    center + new Vector2(size, size),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(size, size),
                    center + new Vector2(-size, size),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(-size, size),
                    center + new Vector2(-size, -size),
                    thickness,
                    color);
                return;
            }

            if (shape == CoffinPipShape.Triangle)
            {
                DrawLine(
                    center + new Vector2(0f, size),
                    center + new Vector2(-size, -size),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(-size, -size),
                    center + new Vector2(size, -size),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(size, -size),
                    center + new Vector2(0f, size),
                    thickness,
                    color);
                return;
            }

            if (shape == CoffinPipShape.Tee)
            {
                DrawLine(
                    center + new Vector2(-size, size),
                    center + new Vector2(size, size),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(0f, size),
                    center + new Vector2(0f, -size),
                    thickness,
                    color);
                return;
            }

            if (shape == CoffinPipShape.HL)
            {
                DrawLine(
                    center + new Vector2(-size, 0f),
                    center + new Vector2(size, 0f),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(-size, 0f),
                    center + new Vector2(-size, size),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(size, 0f),
                    center + new Vector2(size, size),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(0f, 0f),
                    center + new Vector2(0f, -size),
                    thickness,
                    color);
                return;
            }

            if (shape == CoffinPipShape.Bracket)
            {
                float arm = size * 0.45f;
                DrawLine(
                    center + new Vector2(-size, -size),
                    center + new Vector2(-size + arm, -size),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(-size, -size),
                    center + new Vector2(-size, -size + arm),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(size - arm, -size),
                    center + new Vector2(size, -size),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(size, -size),
                    center + new Vector2(size, -size + arm),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(-size, size - arm),
                    center + new Vector2(-size, size),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(-size, size),
                    center + new Vector2(-size + arm, size),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(size, size - arm),
                    center + new Vector2(size, size),
                    thickness,
                    color);
                DrawLine(
                    center + new Vector2(size - arm, size),
                    center + new Vector2(size, size),
                    thickness,
                    color);
                return;
            }

            if (shape == CoffinPipShape.Asterisk)
            {
                float asteriskInner = Mathf.Max(
                    1f,
                    size * Mathf.Clamp01(gap));
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI * 0.25f;
                    Vector2 direction = new Vector2(
                        Mathf.Cos(angle),
                        Mathf.Sin(angle));
                    DrawLine(
                        center + direction * asteriskInner,
                        center + direction * size,
                        thickness,
                        color);
                }

                return;
            }

            if (shape == CoffinPipShape.DoubleRing)
            {
                DrawCircle(center, size, 24, thickness, color);
                DrawCircle(
                    center,
                    size * 0.55f,
                    20,
                    Mathf.Max(1f, thickness * 0.8f),
                    color);
                return;
            }

            if (shape == CoffinPipShape.DashedRing)
            {
                for (int i = 0; i < 8; i++)
                {
                    float start = i * 45f + 6f;
                    DrawArc(
                        center,
                        size,
                        start,
                        start + 33f,
                        6,
                        thickness,
                        color);
                }

                return;
            }

            float inner = Mathf.Max(1f, size * Mathf.Clamp01(gap));
            if (shape == CoffinPipShape.Cross)
            {
                DrawLine(
                    new Rect(
                        center.x - size,
                        center.y - thickness * 0.5f,
                        size - inner,
                        thickness),
                    color);
                DrawLine(
                    new Rect(
                        center.x + inner,
                        center.y - thickness * 0.5f,
                        size - inner,
                        thickness),
                    color);
                DrawLine(
                    new Rect(
                        center.x - thickness * 0.5f,
                        center.y - size,
                        thickness,
                        size - inner),
                    color);
                DrawLine(
                    new Rect(
                        center.x - thickness * 0.5f,
                        center.y + inner,
                        thickness,
                        size - inner),
                    color);
                return;
            }

            if (shape == CoffinPipShape.Gate)
            {
                float arm = size * 0.55f;
                DrawLine(
                    new Rect(center.x - size, center.y - size, arm, thickness),
                    color);
                DrawLine(
                    new Rect(center.x - size, center.y - size, thickness, arm),
                    color);
                DrawLine(
                    new Rect(
                        center.x + size - arm,
                        center.y - size,
                        arm,
                        thickness),
                    color);
                DrawLine(
                    new Rect(
                        center.x + size - thickness,
                        center.y - size,
                        thickness,
                        arm),
                    color);
                DrawLine(
                    new Rect(center.x - size, center.y + size - thickness, arm, thickness),
                    color);
                DrawLine(
                    new Rect(center.x - size, center.y + size - arm, thickness, arm),
                    color);
                DrawLine(
                    new Rect(
                        center.x + size - arm,
                        center.y + size - thickness,
                        arm,
                        thickness),
                    color);
                DrawLine(
                    new Rect(
                        center.x + size - thickness,
                        center.y + size - arm,
                        thickness,
                        arm),
                    color);
                return;
            }

            // Chevron
            DrawLine(
                center + new Vector2(-size, size * 0.5f),
                center + new Vector2(0f, -size * 0.5f),
                thickness,
                color);
            DrawLine(
                center + new Vector2(0f, -size * 0.5f),
                center + new Vector2(size, size * 0.5f),
                thickness,
                color);
        }

        private void DrawNotches(
            Aircraft aircraft,
            Camera camera,
            CoffinHudSettings settings,
            IReadOnlyList<CoffinNotch> notches,
            float font,
            float opacity)
        {
            if (!settings.ShowNotchIndicator ||
                aircraft == null ||
                camera == null ||
                notches == null ||
                notches.Count == 0)
            {
                return;
            }

            for (int i = 0; i < notches.Count; i++)
            {
                CoffinNotch notch = notches[i];
                Vector3 world = aircraft.transform.position +
                                notch.Direction * 1000f;
                Vector2 point;
                if (!TryProject(camera, world, out point))
                {
                    continue;
                }

                if (!_projectionRect.Contains(point))
                {
                    continue;
                }

                Color notchColor = notch.Color;
                notchColor.a *= opacity;
                DrawDiamond(point, 6f, 1.5f, notchColor);
                string label = "[" + notch.SeekerType + "] " +
                    FormatRange(notch.Distance, settings.Units);
                float labelSize = font * 0.62f;
                float labelWidth = _font.Measure(
                    label,
                    labelSize,
                    false);
                Rect labelRect = new Rect(
                    point.x + 9f,
                    point.y - labelSize * 0.55f,
                    labelWidth,
                    labelSize * 1.1f);
                if (!OverlapsLabel(labelRect))
                {
                    DrawText(
                        label,
                        labelRect.x,
                        labelRect.y,
                        labelSize,
                        notchColor);
                    _labelRects.Add(labelRect);
                }
            }
        }

        private static void DrawDiamond(
            Vector2 center,
            float size,
            float thickness,
            Color color)
        {
            Vector2 top = center + new Vector2(0f, size);
            Vector2 right = center + new Vector2(size, 0f);
            Vector2 bottom = center + new Vector2(0f, -size);
            Vector2 left = center + new Vector2(-size, 0f);
            DrawLine(top, right, thickness, color);
            DrawLine(right, bottom, thickness, color);
            DrawLine(bottom, left, thickness, color);
            DrawLine(left, top, thickness, color);
        }

        private void DrawHitmarkers(
            Camera camera,
            CoffinHudSettings settings,
            IReadOnlyList<CoffinHitmark> hitmarks,
            float opacity)
        {
            CoffinMarkerSettings markers = settings.Markers;
            if (markers == null ||
                !markers.ShowHitmarker ||
                hitmarks == null ||
                hitmarks.Count == 0)
            {
                return;
            }

            float size = Mathf.Clamp(
                Screen.height * 0.006f,
                4f,
                14f) * Mathf.Max(0.2f, markers.HitmarkerSize);
            float thickness = Mathf.Max(1f, markers.HitmarkerThickness);
            Color color = markers.HitmarkerColor;
            color.a *= Mathf.Clamp01(markers.HitmarkerOpacity) *
                       Mathf.Clamp01(opacity);
            float life = Mathf.Max(0.05f, markers.HitmarkerDuration);
            float now = Time.timeSinceLevelLoad;
            for (int i = 0; i < hitmarks.Count; i++)
            {
                CoffinHitmark hit = hitmarks[i];
                Vector2 point;
                if (!TryProject(camera, hit.WorldPosition, out point))
                {
                    continue;
                }

                if (!_projectionRect.Contains(point))
                {
                    continue;
                }

                float age = Mathf.Clamp01((now - hit.HitTime) / life);
                Color markerColor = color;
                markerColor.a *= Mathf.Lerp(1f, 0.35f, age);
                DrawRectOutline(
                    new Rect(
                        point.x - size * 0.5f,
                        point.y - size * 0.5f,
                        size,
                        size),
                    thickness,
                    markerColor);
            }
        }

        private int DrawTargets(
            Aircraft aircraft,
            Camera camera,
            CoffinHudSettings settings,
            IReadOnlyList<HudTargetContact> contacts,
            float font,
            float opacity)
        {
            if (contacts == null || contacts.Count == 0)
            {
                return 0;
            }

            CoffinMarkerSettings markers = settings.Markers;
            if (markers == null)
            {
                return 0;
            }

            int max = Mathf.Clamp(settings.MaxTargets, 1, 64);
            int airDrawn = 0;
            int groundDrawn = 0;
            int friendlyDrawn = 0;
            int drawn = 0;
            bool nezDrawn = false;
            float nukeAmount = settings.NukeDistortion
                ? Mathf.Clamp01(settings.NukeStrength * 90f)
                : 0f;
            float screenHeight = Screen.height;
            _labelRects.Clear();
            float baseSize = Mathf.Clamp(
                screenHeight * 0.036f,
                14f,
                56f) * Mathf.Clamp(markers.Size, 0.4f, 2.5f);
            WeaponStation station = aircraft.weaponManager != null
                ? aircraft.weaponManager.currentWeaponStation
                : null;
            bool gunSelected = station != null &&
                               station.WeaponInfo != null &&
                               station.WeaponInfo.gun;
            for (int i = 0; i < contacts.Count && drawn < max; i++)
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

                if (contact.IsAircraft &&
                    airDrawn >= settings.MaxAirMarkers)
                {
                    continue;
                }

                if (contact.IsGround &&
                    groundDrawn >= settings.MaxGroundMarkers)
                {
                    continue;
                }

                if (contact.IsFriendly &&
                    friendlyDrawn >= settings.MaxFriendlyMarkers)
                {
                    continue;
                }

                Vector2 point;
                if (!TryProject(camera, contact.Position, out point))
                {
                    continue;
                }

                if (point.x < _projectionRect.x + 10f ||
                    point.x > _projectionRect.xMax - 10f ||
                    point.y < _projectionRect.y + 10f ||
                    point.y > _projectionRect.yMax - 10f)
                {
                    continue;
                }

                bool locked = contact.IsLocked;
                float nukeFlicker = 1f;
                bool nukeDropLabel = false;
                if (nukeAmount > 0.001f)
                {
                    int id = contact.Unit.GetInstanceID();
                    float phase = settings.NukeTime * 27f +
                                  id * 0.37f +
                                  settings.NukeSeed * 0.01f;
                    float jitterX = (Mathf.PerlinNoise(phase, 0.13f) - 0.5f) * 2f;
                    float jitterY = (Mathf.PerlinNoise(0.71f, phase) - 0.5f) * 2f;
                    float grid = Mathf.Lerp(2f, 12f, nukeAmount);
                    point.x = Mathf.Round(
                        (point.x + jitterX * (3f + 14f * nukeAmount)) / grid) * grid;
                    point.y = Mathf.Round(
                        (point.y + jitterY * (3f + 14f * nukeAmount)) / grid) * grid;
                    nukeFlicker = 0.45f + 0.55f *
                        (0.5f + 0.5f * Mathf.Sin(phase * 3.7f));
                    nukeDropLabel = Mathf.Repeat(
                        settings.NukeTime * 19f + id * 0.17f,
                        1f) > 0.86f;
                }

                CoffinMarkerShape shape;
                Color markerColor;
                if (locked)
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

                markerColor.a *= Mathf.Clamp01(markers.Opacity) *
                                 Mathf.Clamp01(opacity);
                float envelopeMin = 0f;
                float envelopeNez = 0f;
                float envelopeMax = 0f;
                bool inRange = false;
                bool inNez = false;
                if (locked)
                {
                    CoffinWeaponEnvelope.Compute(
                        aircraft,
                        station,
                        contact,
                        settings.Envelope,
                        out envelopeMin,
                        out envelopeNez,
                        out envelopeMax,
                        out inRange,
                        out inNez);
                    if (inRange &&
                        settings.Envelope.ShowShoot &&
                        Mathf.Repeat(
                            Time.unscaledTime *
                            Mathf.Max(0.5f, settings.Envelope.ShootFlashRate),
                            1f) < 0.55f)
                    {
                        markerColor = settings.Envelope.ShootColor;
                    }
                }

                if (nukeAmount > 0.001f)
                {
                    markerColor.a *= nukeFlicker;
                }

                CoffinMarkerRenderer.DrawMarker(
                    point,
                    baseSize * (locked ? 1.12f : 1f),
                    shape,
                    markerColor,
                    markers.Thickness * (locked ? 1.15f : 1f),
                    markers.Gap);

                string label = BuildTargetLabel(
                    contact,
                    markers,
                    settings.Units);
                if (!nukeDropLabel && !string.IsNullOrEmpty(label))
                {
                    float labelSize = font * 0.72f *
                                      Mathf.Max(0.5f, markers.LabelScale);
                    float labelWidth = _font.Measure(
                        label,
                        labelSize,
                        false);
                    Rect labelRect = new Rect(
                        point.x + baseSize * 0.7f,
                        point.y - labelSize * 0.55f,
                        labelWidth,
                        labelSize * 1.1f);
                    if (!OverlapsLabel(labelRect))
                    {
                        DrawText(
                            label,
                            labelRect.x,
                            labelRect.y,
                            labelSize,
                            markerColor);
                        _labelRects.Add(labelRect);
                    }
                }

                if (!nukeDropLabel && contact.IsFriendly && !locked)
                {
                    Color tagColor = markers.FriendlyColor;
                    tagColor.a *= Mathf.Clamp01(markers.Opacity) *
                                  Mathf.Clamp01(opacity) *
                                  nukeFlicker;
                    DrawMarkerTag(
                        "FRIENDLY",
                        point,
                        baseSize,
                        font,
                        markers,
                        tagColor,
                        markerColor);
                }

                if (!nukeDropLabel &&
                    locked &&
                    markers.ShowLockedLabel)
                {
                    float labelSize = font * 0.66f *
                                      Mathf.Max(0.5f, markers.LabelScale);
                    float labelWidth = _font.Measure(
                        "LOCKED",
                        labelSize,
                        false);
                    Rect lockedRect = new Rect(
                        point.x - labelWidth * 0.5f,
                        point.y + baseSize * 0.72f,
                        labelWidth,
                        labelSize * 1.1f);
                    if (!OverlapsLabel(lockedRect))
                    {
                        DrawTextCentered(
                            "LOCKED",
                            point.x,
                            lockedRect.y,
                            labelSize,
                            markerColor);
                        _labelRects.Add(lockedRect);
                    }
                }

                if (locked && !nezDrawn)
                {
                    if (settings.Envelope.ShowShoot && inRange)
                    {
                        DrawTextCentered(
                            settings.Envelope.ShootText,
                            point.x,
                            point.y - baseSize * 0.9f,
                            font * 0.82f,
                            settings.Envelope.ShootColor);
                    }

                    // Guns keep the SHOOT cue but do not show a NEZ tape.
                    if (settings.Envelope.ShowNez && !gunSelected)
                    {
                        DrawNezTape(
                            point,
                            baseSize,
                            font,
                            settings,
                            contact,
                            envelopeMin,
                            envelopeNez,
                            envelopeMax,
                            inRange,
                            inNez);
                    }

                    nezDrawn = true;
                }

                if (contact.IsAircraft)
                {
                    airDrawn++;
                }
                else
                {
                    groundDrawn++;
                }

                if (contact.IsFriendly)
                {
                    friendlyDrawn++;
                }

                drawn++;
            }

            return drawn;
        }

        private void DrawMarkerTag(
            string text,
            Vector2 point,
            float size,
            float font,
            CoffinMarkerSettings markers,
            Color color,
            Color fallbackColor)
        {
            float labelSize = font * 0.62f *
                              Mathf.Max(0.5f, markers.LabelScale);
            float width = _font.Measure(text, labelSize, false);
            Rect rect = new Rect(
                point.x - width * 0.5f,
                point.y + size * 0.72f,
                width,
                labelSize * 1.1f);
            if (OverlapsLabel(rect))
            {
                return;
            }

            DrawTextCentered(
                text,
                point.x,
                rect.y,
                labelSize,
                color);
            _labelRects.Add(rect);
        }

        private void DrawNezTape(
            Vector2 point,
            float size,
            float font,
            CoffinHudSettings settings,
            HudTargetContact contact,
            float minRange,
            float nezRange,
            float maxRange,
            bool inRange,
            bool inNez)
        {
            if (maxRange <= minRange)
            {
                return;
            }

            float height = Mathf.Clamp(
                settings.Envelope.TapeHeight,
                60f,
                260f);
            float width = Mathf.Clamp(
                settings.Envelope.TapeWidth,
                40f,
                140f);
            float x = point.x + size * 1.65f;
            if (x + width > Screen.width - 12f)
            {
                x = point.x - size * 1.65f - width;
            }

            x = Mathf.Clamp(x, 12f, Screen.width - width - 12f);
            float top = Mathf.Clamp(
                point.y - height * 0.5f,
                12f,
                Screen.height - height - 12f);
            float bottom = top + height;
            Color color = settings.Envelope.NezColor;
            color.a *= Mathf.Clamp01(settings.Markers != null
                ? settings.Markers.Opacity
                : 1f);
            Color dim = color;
            dim.a *= 0.42f;
            Color shoot = inNez
                ? settings.Envelope.ShootColor
                : dim;

            DrawLine(new Rect(x, top, 2f, height), dim);
            DrawLine(
                new Rect(x - 5f, top, 12f, 2f),
                color);
            DrawLine(
                new Rect(x - 5f, bottom - 2f, 12f, 2f),
                color);
            float nezY = Mathf.Lerp(
                bottom,
                top,
                Mathf.InverseLerp(minRange, maxRange, nezRange));
            DrawLine(
                new Rect(x - 8f, nezY - 1f, 20f, 2f),
                shoot);
            float tgtY = Mathf.Lerp(
                bottom,
                top,
                Mathf.InverseLerp(minRange, maxRange, contact.Range));
            DrawLine(
                new Rect(x - 3f, tgtY - 1.5f, 10f, 3f),
                inRange ? settings.Envelope.ShootColor : color);

            DrawText(
                "MAX " + FormatRange(maxRange, settings.Units),
                x + 12f,
                top - font * 0.55f,
                font * 0.64f,
                dim);
            DrawText(
                "NEZ " + FormatRange(nezRange, settings.Units),
                x + 12f,
                nezY - font * 0.55f,
                font * 0.64f,
                shoot);
            DrawText(
                "MIN " + FormatRange(minRange, settings.Units),
                x + 12f,
                bottom - font * 0.55f,
                font * 0.64f,
                dim);
            DrawText(
                "TGT " + FormatRange(contact.Range, settings.Units),
                x + 12f,
                tgtY - font * 0.55f,
                font * 0.66f,
                settings.Envelope.ShootColor);
        }

        private bool OverlapsLabel(Rect rect)
        {
            for (int i = 0; i < _labelRects.Count; i++)
            {
                if (_labelRects[i].Overlaps(rect))
                {
                    return true;
                }
            }

            return false;
        }

        private string BuildTargetLabel(
            HudTargetContact contact,
            CoffinMarkerSettings markers,
            PodUnits units)
        {
            if (contact == null)
            {
                return string.Empty;
            }

            string name = markers.ShowName
                ? (contact.Name ?? string.Empty)
                : string.Empty;
            string type = markers.ShowType
                ? (contact.Type ?? string.Empty)
                : string.Empty;
            if (!string.IsNullOrEmpty(name) &&
                string.Equals(
                    name,
                    type,
                    StringComparison.OrdinalIgnoreCase))
            {
                type = string.Empty;
            }

            string range = markers.ShowRange
                ? FormatRange(contact.Range, units)
                : string.Empty;
            if (!string.IsNullOrEmpty(name) &&
                !string.IsNullOrEmpty(type))
            {
                name = name + " " + type;
            }
            else if (string.IsNullOrEmpty(name) &&
                     !string.IsNullOrEmpty(type))
            {
                name = type;
            }

            if (!string.IsNullOrEmpty(name) &&
                !string.IsNullOrEmpty(range))
            {
                return name + "  " + range;
            }

            return !string.IsNullOrEmpty(name)
                ? name
                : range;
        }

        private bool TryProject(
            Camera camera,
            Vector3 world,
            out Vector2 point)
        {
            point = Vector2.zero;
            if (camera == null)
            {
                return false;
            }

            Vector3 viewport = camera.WorldToViewportPoint(world);
            if (viewport.z <= 0.01f)
            {
                return false;
            }

            if (viewport.x < -0.1f ||
                viewport.x > 1.1f ||
                viewport.y < -0.1f ||
                viewport.y > 1.1f)
            {
                return false;
            }

            point = new Vector2(
                _projectionRect.x + viewport.x * _projectionRect.width,
                _projectionRect.yMax - viewport.y * _projectionRect.height);
            return true;
        }

        private void DrawText(
            string text,
            float x,
            float y,
            float size,
            Color color)
        {
            _font.Draw(text, x, y, size, color, false);
        }

        private void DrawTextRight(
            string text,
            float right,
            float y,
            float size,
            Color color)
        {
            _font.DrawRight(text, right, y, size, color, false);
        }

        private void DrawTextCentered(
            string text,
            float centerX,
            float y,
            float size,
            Color color)
        {
            _font.DrawCentered(
                text,
                centerX,
                y,
                size,
                color,
                false);
        }

        private static void DrawLine(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static void Fill(Rect rect, Color color)
        {
            DrawLine(rect, color);
        }

        private static void DrawRectOutline(
            Rect rect,
            float thickness,
            Color color)
        {
            DrawLine(
                new Rect(rect.x, rect.y, rect.width, thickness),
                color);
            DrawLine(
                new Rect(
                    rect.x,
                    rect.yMax - thickness,
                    rect.width,
                    thickness),
                color);
            DrawLine(
                new Rect(rect.x, rect.y, thickness, rect.height),
                color);
            DrawLine(
                new Rect(
                    rect.xMax - thickness,
                    rect.y,
                    thickness,
                    rect.height),
                color);
        }

        private static void DrawLine(
            Vector2 a,
            Vector2 b,
            float thickness,
            Color color)
        {
            Vector2 delta = b - a;
            float length = delta.magnitude;
            if (length < 0.01f)
            {
                return;
            }

            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            Matrix4x4 previous = GUI.matrix;
            Color previousColor = GUI.color;
            try
            {
                GUIUtility.RotateAroundPivot(angle, a);
                GUI.color = color;
                GUI.DrawTexture(
                    new Rect(
                        a.x,
                        a.y - thickness * 0.5f,
                        length,
                        Mathf.Max(1f, thickness)),
                    Texture2D.whiteTexture);
            }
            finally
            {
                GUI.matrix = previous;
                GUI.color = previousColor;
            }
        }

        private static void DrawCircle(
            Vector2 center,
            float radius,
            int segments,
            float thickness,
            Color color)
        {
            segments = Mathf.Clamp(segments, 8, 64);
            Vector2 previous = center + new Vector2(radius, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Vector2 current = center + new Vector2(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius);
                DrawLine(previous, current, thickness, color);
                previous = current;
            }
        }

        private static void DrawArc(
            Vector2 center,
            float radius,
            float startDegrees,
            float endDegrees,
            int segments,
            float thickness,
            Color color)
        {
            if (segments < 2)
            {
                return;
            }

            Vector2 previous = center + new Vector2(
                Mathf.Cos(startDegrees * Mathf.Deg2Rad) * radius,
                Mathf.Sin(startDegrees * Mathf.Deg2Rad) * radius);
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = Mathf.Lerp(
                    startDegrees,
                    endDegrees,
                    t) * Mathf.Deg2Rad;
                Vector2 current = center + new Vector2(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius);
                DrawLine(previous, current, thickness, color);
                previous = current;
            }
        }

        private static string FormatSigned(float value)
        {
            int rounded = Mathf.RoundToInt(value);
            return rounded >= 0
                ? "+" + rounded.ToString("0")
                : rounded.ToString("0");
        }

        private static string FormatRange(float meters, PodUnits units)
        {
            if (units == PodUnits.Imperial)
            {
                float nauticalMiles = meters * 0.000539957f;
                return nauticalMiles >= 0.1f
                    ? nauticalMiles.ToString("0.0") + "NM"
                    : Mathf.RoundToInt(meters * 3.28084f)
                        .ToString("0") + "FT";
            }

            return meters >= 1000f
                ? (meters / 1000f).ToString("0.0") + "KM"
                : Mathf.RoundToInt(meters).ToString("0") + "M";
        }

        private static float SpeedOfSound(float altitudeMeters)
        {
            return 340.3f - Mathf.Clamp(
                altitudeMeters,
                0f,
                11000f) * 0.0039f;
        }
    }
}
