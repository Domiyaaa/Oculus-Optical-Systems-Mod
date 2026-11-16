using System;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal struct PodHudSettings
    {
        public Color Color;
        public float Opacity;
        public float Scale;
        public PodUnits Units;
        public PodHudFontStyle FontStyle;
        public PodHudBoxStyle BoxStyle;
        public bool TextShadow;
        public float BoxOpacity;
        public Color BoxColor;
        public float BoxPadding;
        public bool BoxBorder;
        public float LineThickness;
        public float LineOpacity;
        public bool FixedSymbology;
        public PodTdCursorStyle TdCursorStyle;
        public float TdCursorScale;
        public Texture2D TdTexture;
        public float TdAspect;
        public bool TdUseTargetColor;
        public float TdGateSize;
        public float TdCornerLength;
        public float TdGap;
        public float TdLineThickness;
        public float TdDotSize;
        public float TdOpacity;
        public float TdSecondaryScale;
        public bool TdShowGate;
        public bool TdShowCornerTicks;
        public bool TdShowCrosshair;
        public bool TdShowCenterDot;
        public bool TdShowLabel;
        public bool TdShowLockState;
        public bool TdShowRange;
        public bool TdShowBearing;
        public bool TdShowClass;
        public bool TdShowSecondaryLabels;
        public Color TdLostColor;
        public bool PrimaryContourActive;
        public PodHudLineMode LineMode;
        public bool ShowReticle;
        public bool ShowFpm;
        public bool ShowWaterline;
        public bool ShowHeading;
        public bool ShowBankScale;
        public bool ShowWptSymbol;
        public bool ShowEdgeCues;
        public bool ShowSteering;
        public bool ShowZoom;
        public bool ShowSubmode;
        public bool ShowFlight;
        public bool ShowNavigation;
        public bool ShowTarget;
        public bool ShowTrackMode;
        public bool ShowLaser;
        public bool ShowAg;
        public bool ShowSensor;
        public bool ShowTargetList;
        public int TargetListMax;
        public bool LineTest;
        public float BaseFov;
        public string LaserCode;
        public float AimpointOffsetRight;
        public float AimpointOffsetUp;
    }

    internal sealed class PodHudRenderer
    {
        private sealed class HudState
        {
            public bool Valid;
            public PodSubmode Submode;
            public Vector3 AircraftPosition;
            public Vector3 PodPosition;
            public Vector3 Velocity;
            public Vector3 Forward;
            public float Heading;
            public float Pitch;
            public float Bank;
            public float Ias;
            public float Altitude;
            public float VerticalSpeed;
            public float Mach;
            public float G;
            public float RadarAltitude;
            public float GroundSpeed;

            public bool HasTarget;
            public bool Live;
            public bool Lost;
            public bool AutoAcquired;
            public string TargetName = "NO TGT";
            public string TargetClass = "UNK";
            public Vector3 TargetPosition;
            public float TargetRange;
            public float TargetSlant;
            public float TargetBearing;
            public float TargetRadius;
            public PodTrackMode TrackMode;
            public PodTargetInfo[] Targets = Array.Empty<PodTargetInfo>();
            public int PrimaryTargetIndex;

            public bool HasWpt;
            public Vector3 WptPosition;
            public string WptLabel = "WPT";
            public float WptRange;
            public float WptBearing;
            public float WptTime;

            public bool HasStpt;
            public float StptRange;
            public float StptBearing;
            public float StptTime;

            public bool HasLaser;
            public bool LaserArmed;
            public bool LaserReady;
            public bool LaserFiring;
            public bool LaserTracking;
            public bool LaserRanging;
            public bool LaserInhibit;
            public string LaserCode = "1688";

            public bool HasAg;
            public string AgName = "AG";
            public float AgRange;
            public float AgSlant;
            public float AgTof;
            public float AgTtr;
            public float AgTti;
            public bool AgInLar;
            public float AgLarMin;
            public float AgLarMax;

            public bool FlirActive;
            public bool Slaved;
            public bool Boresight;
            public bool Snowplow;
            public bool GroundStabilized;
            public bool TrackValid;
            public bool TrackLost;

            public float PodAzimuth;
            public float PodElevation;
            public float SlewError;
            public float CameraFov;
            public float BaseFov;
        }

        private readonly Action<string> _log;
        private readonly PodHudFont _font = new PodHudFont();
        private bool _fontLoadRequested;
        private PodHudSettings _activeSettings;
        private float _activeFont = 14f;

        public bool LastTargetProjected { get; private set; }
        public bool LastTargetOnScreen { get; private set; }
        public bool LastTargetBehind { get; private set; }
        public Vector2 LastTargetScreenPoint { get; private set; }

        public PodHudRenderer(Action<string> log)
        {
            _log = log;
        }

        public void Dispose()
        {
            _font.Dispose();
        }

        public void Draw(
            Rect hudRect,
            Aircraft aircraft,
            PodTargetState target,
            PodNavState nav,
            PodCameraController pod,
            Camera podCamera,
            PodSubmode submode,
            PodHudSettings settings)
        {
            if (hudRect.width < 80f ||
                hudRect.height < 80f ||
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
            Vector2 size = new Vector2(hudRect.width, hudRect.height);
            HudState state = BuildState(
                aircraft,
                target,
                nav,
                pod,
                podCamera,
                settings);
            if (!state.Valid)
            {
                return;
            }

            state.Submode = submode;
            Color previous = GUI.color;
            GUI.BeginGroup(hudRect);
            try
            {
                Color color = settings.Color;
                color.a *= Mathf.Clamp01(settings.Opacity);
                float font = Mathf.Clamp(
                    size.y * 0.021f,
                    11f,
                    28f) * Mathf.Max(0.5f, settings.Scale);
                _activeSettings = settings;
                _activeFont = font;
                LastTargetProjected = false;
                LastTargetOnScreen = false;
                LastTargetBehind = false;
                LastTargetScreenPoint = Vector2.zero;

                if (settings.LineTest)
                {
                    DrawLineTest(size, font, color);
                    DrawSubmodeLabel(state, settings, size, font, color);
                    return;
                }

                if (submode == PodSubmode.Declutter)
                {
                    DrawDeclutter(
                        state,
                        settings,
                        size,
                        font,
                        color,
                        podCamera);
                }
                else
                {
                    DrawInformation(
                        state,
                        settings,
                        size,
                        font,
                        color,
                        podCamera);
                }
            }
            catch (Exception exception)
            {
                _log?.Invoke(
                    "Pod HUD draw failed: " + exception.Message);
            }
            finally
            {
                GUI.EndGroup();
                GUI.color = previous;
            }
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

        private static HudState BuildState(
            Aircraft aircraft,
            PodTargetState target,
            PodNavState nav,
            PodCameraController pod,
            Camera podCamera,
            PodHudSettings settings)
        {
            HudState state = new HudState();
            if (aircraft == null)
            {
                return state;
            }

            state.Valid = true;
            Transform transform = aircraft.transform;
            state.AircraftPosition = transform.position;
            state.Velocity = aircraft.rb != null
                ? aircraft.rb.velocity
                : Vector3.zero;
            Vector3 forward = transform.forward;
            state.Forward = forward;
            state.Heading = Mathf.Repeat(
                Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg,
                360f);
            state.Pitch = Mathf.Asin(
                Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            state.Bank = Vector3.SignedAngle(
                Vector3.up,
                transform.up,
                forward);
            state.GroundSpeed = aircraft.speed;
            bool imperial = settings.Units == PodUnits.Imperial;
            float speedScale = imperial ? 1.94384f : 3.6f;
            float altitudeScale = imperial ? 3.28084f : 1f;
            float verticalScale = imperial ? 196.85f : 60f;
            state.Ias = aircraft.speed * speedScale;
            state.Altitude = transform.position.y * altitudeScale;
            state.VerticalSpeed = state.Velocity.y * verticalScale;
            state.G = aircraft.gForce;
            state.RadarAltitude = aircraft.radarAlt * altitudeScale;
            float altitudeMeters = Mathf.Max(0f, transform.position.y);
            float speedOfSound = SpeedOfSound(altitudeMeters);
            state.Mach = aircraft.speed / Mathf.Max(speedOfSound, 1f);
            state.PodPosition = pod != null
                ? pod.Position
                : transform.position;
            state.CameraFov = podCamera != null
                ? podCamera.fieldOfView
                : 60f;
            state.BaseFov = settings.BaseFov > 0.1f
                ? settings.BaseFov
                : state.CameraFov;
            state.PodAzimuth = pod != null ? pod.AzimuthDeg : 0f;
            state.PodElevation = pod != null ? pod.ElevationDeg : 0f;
            state.SlewError = pod != null ? pod.SlewErrorDeg : 0f;

            if (target != null)
            {
                state.HasTarget = target.HasTarget;
                state.Live = target.Live;
                state.Lost = target.Lost;
                state.AutoAcquired = target.AutoAcquired;
                state.TargetName = string.IsNullOrEmpty(target.Name)
                    ? (target.HasTarget ? "TARGET" : "NO TGT")
                    : target.Name;
                state.TargetClass = target.ClassName;
                state.TargetPosition = target.Position;
                state.TargetRange = target.Range;
                state.TargetRadius = target.Radius;
                state.TargetSlant = Vector3.Distance(
                    transform.position,
                    target.Position);
                Vector3 targetDelta = target.Position - transform.position;
                state.TargetBearing = Mathf.Repeat(
                    Mathf.Atan2(targetDelta.x, targetDelta.z) *
                    Mathf.Rad2Deg,
                    360f);
                state.TrackMode = target.Mode;
                state.PrimaryTargetIndex = target.PrimaryIndex;
                int targetCount = target.Targets.Count;
                if (targetCount > 0)
                {
                    state.Targets = new PodTargetInfo[targetCount];
                    target.Targets.CopyTo(state.Targets);
                }
                else
                {
                    state.Targets = Array.Empty<PodTargetInfo>();
                }
            }

            if (nav != null && nav.HasWaypoint)
            {
                state.HasWpt = true;
                state.WptPosition = nav.WaypointPosition;
                state.WptLabel = nav.WaypointLabel;
                state.WptRange = nav.WaypointRange;
                state.WptBearing = nav.WaypointBearing;
                state.WptTime = nav.WaypointTime;
            }

            if (state.HasTarget)
            {
                state.HasStpt = true;
                state.StptRange = state.TargetRange;
                state.StptBearing = state.TargetBearing;
                state.StptTime = state.TargetRange /
                                 Mathf.Max(state.GroundSpeed, 1f);
            }

            LaserDesignator designator = null;
            try
            {
                designator = aircraft.GetLaserDesignator();
            }
            catch
            {
                designator = null;
            }

            WeaponStation station = aircraft.weaponManager != null
                ? aircraft.weaponManager.currentWeaponStation
                : null;
            WeaponInfo weaponInfo = station != null
                ? station.WeaponInfo
                : null;
            bool laserStation = weaponInfo != null &&
                                weaponInfo.laserGuided;
            int lasedCount = 0;
            try
            {
                lasedCount = designator != null
                    ? designator.LasedTargetCount()
                    : 0;
            }
            catch
            {
                lasedCount = 0;
            }

            bool safety = false;
            try
            {
                safety = station != null && station.SafetyIsOn(aircraft);
            }
            catch
            {
                safety = false;
            }

            state.HasLaser = designator != null || laserStation;
            state.LaserTracking = lasedCount > 0;
            state.LaserArmed = state.HasLaser && !safety;
            int ammoLoaded = station != null ? station.GetAmmoLoaded() : 0;
            int ammoTotal = station != null ? station.GetAmmoTotal() : 0;
            state.LaserReady = state.LaserArmed &&
                               (station == null ||
                                ammoLoaded > 0 ||
                                ammoTotal > 0);
            state.LaserFiring = laserStation &&
                                station != null &&
                                Time.unscaledTime -
                                station.LastFiredTime < 0.4f;
            state.LaserRanging = state.HasTarget &&
                                 state.TargetRange > 0.1f;
            state.LaserInhibit = state.HasLaser &&
                                 (safety || !state.LaserReady);
            state.LaserCode = string.IsNullOrEmpty(settings.LaserCode)
                ? "1688"
                : settings.LaserCode;

            if (state.LaserTracking)
            {
                state.TrackMode = PodTrackMode.LaserSpot;
            }
            else if (state.HasLaser && state.Live)
            {
                state.TrackMode = PodTrackMode.LaserSearch;
            }
            else if (state.Live)
            {
                state.TrackMode = PodTrackMode.Point;
            }
            else if (state.Lost)
            {
                state.TrackMode =
                    state.TargetClass == "GND" ||
                    state.TargetClass == "SEA" ||
                    state.TargetClass == "BLDG"
                        ? PodTrackMode.Area
                        : PodTrackMode.Inertial;
            }

            bool agWeapon = weaponInfo != null &&
                            (weaponInfo.bomb || weaponInfo.glideBomb) &&
                            state.HasTarget &&
                            state.TargetClass != "AIR";
            if (agWeapon)
            {
                state.HasAg = true;
                state.AgName = !string.IsNullOrEmpty(weaponInfo.shortName)
                    ? weaponInfo.shortName
                    : (!string.IsNullOrEmpty(weaponInfo.weaponName)
                        ? weaponInfo.weaponName
                        : "AG");
                Vector3 targetDelta = state.TargetPosition -
                                      state.AircraftPosition;
                state.AgRange = new Vector2(
                    targetDelta.x,
                    targetDelta.z).magnitude;
                state.AgSlant = targetDelta.magnitude;
                float height = Mathf.Max(
                    0f,
                    state.AircraftPosition.y -
                    state.TargetPosition.y);
                float verticalVelocity = state.Velocity.y;
                float gravity = 9.81f *
                                Mathf.Max(weaponInfo.gravMult, 0.1f);
                float discriminant = verticalVelocity *
                                     verticalVelocity +
                                     2f * gravity * height;
                state.AgTof = discriminant > 0f
                    ? (verticalVelocity +
                       Mathf.Sqrt(discriminant)) / gravity
                    : Mathf.Sqrt(2f * height / gravity);
                state.AgTti = state.AgTof;
                state.AgTtr = state.AgRange /
                              Mathf.Max(state.GroundSpeed, 1f);
                float maxRange = Mathf.Max(
                    100f,
                    state.GroundSpeed *
                    Mathf.Max(state.AgTof, 0.1f) *
                    (weaponInfo.glideBomb ? 3f : 1.15f));
                state.AgLarMax = maxRange;
                state.AgLarMin = maxRange * 0.15f;
                state.AgInLar = state.AgRange >= state.AgLarMin &&
                                state.AgRange <= state.AgLarMax;
            }

            state.FlirActive = true;
            state.Slaved = state.Live;
            state.Boresight = !state.HasTarget && !state.Lost;
            state.Snowplow = !state.HasTarget && !state.Lost;
            state.GroundStabilized = state.HasTarget &&
                                     (state.Lost ||
                                      state.TargetClass == "GND" ||
                                      state.TargetClass == "SEA" ||
                                      state.TargetClass == "BLDG");
            state.TrackValid = state.Live;
            state.TrackLost = state.Lost;
            return state;
        }

        private static bool LineEnabled(
            PodHudSettings settings,
            bool essential,
            bool toggle)
        {
            switch (settings.LineMode)
            {
                case PodHudLineMode.None:
                    return false;
                case PodHudLineMode.Essential:
                    return essential;
                default:
                    return toggle;
            }
        }

        private void DrawInformation(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color,
            Camera camera)
        {
            float margin = size.y * 0.035f;
            if (LineEnabled(settings, false, settings.ShowHeading))
            {
                DrawHeadingBox(state, size, font, color, margin);
            }

            if (settings.ShowSubmode)
            {
                DrawSubmodeLabel(state, settings, size, font, color);
            }

            if (settings.ShowFlight)
            {
                DrawFlightBlock(
                    state,
                    settings,
                    size,
                    font,
                    color,
                    margin);
            }

            if (settings.ShowNavigation)
            {
                DrawNavigationBlock(
                    state,
                    settings,
                    size,
                    font,
                    color,
                    margin);
            }

            if (settings.ShowTrackMode || settings.ShowSensor)
            {
                DrawStatusBlock(
                    state,
                    settings,
                    size,
                    font,
                    color,
                    margin);
            }

            if (settings.ShowTarget)
            {
                DrawTargetBlock(
                    state,
                    settings,
                    size,
                    font,
                    color,
                    margin);
            }

            if (settings.ShowTargetList)
            {
                DrawTargetListBlock(
                    state,
                    settings,
                    size,
                    font,
                    color,
                    margin);
            }

            if (settings.ShowAg)
            {
                DrawAgBlock(
                    state,
                    settings,
                    size,
                    font,
                    color,
                    margin);
            }

            if (settings.ShowLaser)
            {
                DrawLaserBlock(
                    state,
                    settings,
                    size,
                    font,
                    color,
                    margin);
            }

            if (settings.ShowSensor)
            {
                DrawSensorBlock(
                    state,
                    settings,
                    size,
                    font,
                    color,
                    margin);
            }

            if (settings.ShowZoom)
            {
                DrawZoomBlock(
                    state,
                    settings,
                    size,
                    font,
                    color,
                    margin);
            }

            DrawCenterSymbols(
                state,
                settings,
                size,
                font,
                color,
                camera,
                true);
        }

        private void DrawDeclutter(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color,
            Camera camera)
        {
            if (LineEnabled(settings, true, settings.ShowReticle))
            {
                DrawLosReticle(size, font, color);
            }

            if (settings.ShowTarget)
            {
                DrawTargetSymbols(
                    state,
                    settings,
                    size,
                    font,
                    color,
                    camera,
                    false);
            }

            if (settings.ShowSubmode)
            {
                DrawSubmodeLabel(state, settings, size, font, color);
            }

            if (settings.ShowZoom)
            {
                DrawZoomBlock(
                    state,
                    settings,
                    size,
                    font,
                    color,
                    size.y * 0.035f);
            }
        }

        private void DrawSubmodeLabel(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color)
        {
            string label = state.Submode == PodSubmode.Declutter
                ? "DECL"
                : "INFO";
            float margin = size.y * 0.035f;
            float width = _font.Measure(
                label,
                font * 0.82f,
                settings.FontStyle == PodHudFontStyle.Pixelated);
            Rect background = new Rect(
                margin - font * 0.25f,
                margin - font * 0.18f,
                width + font * 0.5f,
                font * 1.15f);
            DrawTextBackground(background, color);
            Text(
                label,
                margin,
                margin,
                font * 0.82f,
                Dim(color, 0.95f));
        }

        private void DrawZoomBlock(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color,
            float margin)
        {
            float zoom = state.CameraFov > 0.01f
                ? state.BaseFov / state.CameraFov
                : 1f;
            string text = "FOV " +
                          state.CameraFov.ToString("0.0") +
                          "  ZOOM " +
                          zoom.ToString("0.0") +
                          "x";
            TextRight(
                text,
                size.x - margin,
                size.y - margin - font * 0.95f,
                font * 0.82f,
                Dim(color, 0.92f));
        }

        private void DrawHeadingBox(
            HudState state,
            Vector2 size,
            float font,
            Color color,
            float margin)
        {
            float centerX = size.x * 0.5f;
            float y = margin * 0.75f;
            DrawRect(
                new Rect(
                    centerX - font * 1.8f,
                    y - font * 0.05f,
                    font * 3.6f,
                    font * 1.35f),
                1.5f,
                color);
            TextCentered(
                Mathf.RoundToInt(state.Heading).ToString("000"),
                centerX,
                y + font * 0.12f,
                font * 0.9f,
                color);
        }

        private void DrawFlightBlock(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color,
            float margin)
        {
            bool imperial = settings.Units == PodUnits.Imperial;
            float x = margin;
            float y = size.y * 0.23f;
            float line = font * 1.18f;
            string[] lines =
            {
                "IAS " + Mathf.RoundToInt(state.Ias).ToString("000") +
                (imperial ? " KTS" : " KMH"),
                "ALT " + Mathf.RoundToInt(state.Altitude).ToString("00000") +
                (imperial ? " FT" : " M"),
                "MACH " + state.Mach.ToString("0.00"),
                "G " + state.G.ToString("0.0"),
                "VS " + FormatSigned(state.VerticalSpeed) +
                (imperial ? " FPM" : " M/S")
            };
            float width = 0f;
            for (int i = 0; i < lines.Length; i++)
            {
                width = Mathf.Max(width, MeasureText(lines[i], font));
            }

            DrawGroupBox(
                x,
                y,
                width + font * 1.4f,
                line * 4.9f + font * 0.5f,
                color);
            for (int i = 0; i < lines.Length; i++)
            {
                Text(lines[i], x, y + line * i, font, color);
            }
        }

        private void DrawNavigationBlock(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color,
            float margin)
        {
            float x = margin;
            float y = size.y * 0.50f;
            float line = font * 1.12f;
            bool imperial = settings.Units == PodUnits.Imperial;
            float width = 0f;
            float nextY = y;
            string wptLabel = state.HasWpt
                ? "WPT " + TrimLabel(state.WptLabel, 10)
                : string.Empty;
            string wptInfo = state.HasWpt
                ? "BRG " + FormatBearing(state.WptBearing) +
                  "  RTG " + FormatRange(state.WptRange, imperial)
                : string.Empty;
            string wptTime = state.HasWpt
                ? "TTG " + FormatTime(state.WptTime)
                : string.Empty;
            string stpt = state.HasStpt
                ? "STPT " + FormatRange(state.StptRange, imperial)
                : string.Empty;
            if (state.HasWpt)
            {
                width = Mathf.Max(width, MeasureText(wptLabel, font));
                width = Mathf.Max(
                    width,
                    MeasureText(wptInfo, font * 0.86f));
                width = Mathf.Max(
                    width,
                    MeasureText(wptTime, font * 0.86f));
                nextY += line * 3.2f;
            }

            if (state.HasStpt)
            {
                width = Mathf.Max(width, MeasureText(stpt, font));
            }

            DrawGroupBox(
                x,
                y,
                width + font * 1.4f,
                line * 4.2f + font * 0.5f,
                color);
            nextY = y;
            if (state.HasWpt)
            {
                Text(wptLabel, x, nextY, font, color);
                Text(
                    wptInfo,
                    x,
                    nextY + line,
                    font * 0.86f,
                    Dim(color, 0.9f));
                Text(
                    wptTime,
                    x,
                    nextY + line * 2f,
                    font * 0.86f,
                    Dim(color, 0.9f));
                nextY += line * 3.2f;
            }

            if (state.HasStpt)
            {
                Text(stpt, x, nextY, font, color);
            }
        }

        private void DrawStatusBlock(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color,
            float margin)
        {
            float right = size.x - margin;
            float y = size.y * 0.23f;
            float line = font * 1.12f;
            string flir = "FLIR ACT";
            string target = "TGT " + ModeLabel(state.TrackMode);
            string track = settings.ShowTrackMode
                ? (state.Live
                    ? "TRACK VALID"
                    : (state.Lost ? "TRACK LOST" : "NO TRACK"))
                : string.Empty;
            float width = MeasureText(flir, font * 0.9f);
            width = Mathf.Max(width, MeasureText(target, font));
            if (track.Length > 0)
            {
                width = Mathf.Max(
                    width,
                    MeasureText(track, font * 0.86f));
            }

            DrawGroupBoxRight(
                right,
                y,
                width + font * 1.4f,
                line * 2.6f + font * 0.5f,
                color);
            TextRight(
                flir,
                right,
                y,
                font * 0.9f,
                Dim(color, 0.9f));
            TextRight(
                target,
                right,
                y + line,
                font,
                color);
            if (track.Length > 0)
            {
                TextRight(
                    track,
                    right,
                    y + line * 2f,
                    font * 0.86f,
                    state.Lost
                        ? new Color(1f, 0.55f, 0.3f, color.a)
                        : color);
            }
        }

        private void DrawTargetBlock(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color,
            float margin)
        {
            float right = size.x - margin;
            float y = size.y * 0.42f;
            float line = font * 1.12f;
            bool imperial = settings.Units == PodUnits.Imperial;
            if (!state.HasTarget)
            {
                string none = "NO TGT";
                float noneWidth = MeasureText(none, font);
                DrawGroupBoxRight(
                    right,
                    y,
                    noneWidth + font * 1.4f,
                    line * 1.5f,
                    color);
                TextRight(none, right, y, font, Dim(color, 0.7f));
                return;
            }

            string name = TrimLabel(state.TargetName, 14);
            string classRange = state.TargetClass + "  " +
                                FormatRange(state.TargetRange, imperial) +
                                (state.AutoAcquired && !state.Lost
                                    ? "  AUTO"
                                    : string.Empty);
            string slant = "SRNG " +
                           FormatRange(state.TargetSlant, imperial) +
                           "  BRG " + FormatBearing(state.TargetBearing);
            string lost = state.Lost
                ? (state.TrackMode == PodTrackMode.Area
                    ? "AREA HOLD"
                    : "INR HOLD")
                : string.Empty;
            float width = MeasureText(name, font);
            width = Mathf.Max(
                width,
                MeasureText(classRange, font * 0.9f));
            width = Mathf.Max(
                width,
                MeasureText(slant, font * 0.86f));
            if (lost.Length > 0)
            {
                width = Mathf.Max(
                    width,
                    MeasureText(lost, font * 0.86f));
            }

            DrawGroupBoxRight(
                right,
                y,
                width + font * 1.4f,
                line * 3.4f + font * 0.5f,
                color);
            TextRight(name, right, y, font, color);
            TextRight(
                classRange,
                right,
                y + line,
                font * 0.9f,
                Dim(color, 0.9f));
            TextRight(
                slant,
                right,
                y + line * 2f,
                font * 0.86f,
                Dim(color, 0.9f));
            if (lost.Length > 0)
            {
                TextRight(
                    lost,
                    right,
                    y + line * 3f,
                    font * 0.86f,
                    new Color(1f, 0.6f, 0.3f, color.a));
            }
        }

        private void DrawTargetListBlock(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color,
            float margin)
        {
            int count = state.Targets != null ? state.Targets.Length : 0;
            if (count == 0)
            {
                return;
            }

            int max = Mathf.Clamp(settings.TargetListMax, 1, 12);
            int rows = Mathf.Min(count, max);
            float right = size.x - margin;
            float y = size.y * 0.53f;
            float line = font * 0.92f;
            bool imperial = settings.Units == PodUnits.Imperial;
            string[] rowText = new string[rows];
            string header = "TGT LIST " + count;
            float width = MeasureText(header, font * 0.78f);
            for (int i = 0; i < rows; i++)
            {
                PodTargetInfo info = state.Targets[i];
                bool primary = info.IsPrimary ||
                               i == state.PrimaryTargetIndex;
                string marker = primary ? ">" : " ";
                string live = info.Live
                    ? string.Empty
                    : " LOST";
                rowText[i] = marker +
                             (i + 1) +
                             " " +
                             TrimLabel(info.Name, 9) +
                             " " +
                             info.ClassName +
                             " " +
                             FormatRange(info.Range, imperial) +
                             "/" +
                             FormatBearing(info.Bearing) +
                             live;
                width = Mathf.Max(
                    width,
                    MeasureText(rowText[i], font * 0.74f));
            }

            DrawGroupBoxRight(
                right,
                y,
                width + font * 1.4f,
                line * (rows + 1) + font * 0.5f,
                color);
            TextRight(
                header,
                right,
                y,
                font * 0.78f,
                Dim(color, 0.9f));
            for (int i = 0; i < rows; i++)
            {
                PodTargetInfo info = state.Targets[i];
                bool primary = info.IsPrimary ||
                               i == state.PrimaryTargetIndex;
                TextRight(
                    rowText[i],
                    right,
                    y + line * (i + 1),
                    font * 0.74f,
                    primary
                        ? color
                        : Dim(color, 0.78f));
            }
        }

        private void DrawAgBlock(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color,
            float margin)
        {
            if (!state.HasAg)
            {
                return;
            }

            float centerX = size.x * 0.5f;
            float y = size.y * 0.785f;
            float line = font * 1.04f;
            bool imperial = settings.Units == PodUnits.Imperial;
            string ag = "AG " + TrimLabel(state.AgName, 10) +
                        "  RNG " + FormatRange(state.AgRange, imperial) +
                        "  LAR " + (state.AgInLar ? "IN" : "OUT");
            string slant = "SRNG " +
                           FormatRange(state.AgSlant, imperial) +
                           "  TOF " + FormatTime(state.AgTof);
            string timing = "TTR " + FormatTime(state.AgTtr) +
                            "  TTI " + FormatTime(state.AgTti);
            float width = MeasureText(ag, font * 0.86f);
            width = Mathf.Max(width, MeasureText(slant, font * 0.78f));
            width = Mathf.Max(width, MeasureText(timing, font * 0.78f));
            DrawGroupBoxCentered(
                centerX,
                y,
                width + font * 1.4f,
                line * 2.9f + font * 0.5f,
                color);
            TextCentered(
                ag,
                centerX,
                y,
                font * 0.86f,
                state.AgInLar
                    ? color
                    : new Color(1f, 0.55f, 0.3f, color.a));
            TextCentered(
                slant,
                centerX,
                y + line,
                font * 0.78f,
                Dim(color, 0.9f));
            TextCentered(
                timing,
                centerX,
                y + line * 2f,
                font * 0.78f,
                Dim(color, 0.9f));
        }

        private void DrawLaserBlock(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color,
            float margin)
        {
            if (!state.HasLaser)
            {
                return;
            }

            float right = size.x - margin;
            float y = size.y * 0.73f;
            float line = font * 0.98f;
            float nextY = y;
            string armed = string.Empty;
            if (state.LaserArmed)
            {
                armed = "L ARM";
            }

            if (state.LaserReady)
            {
                armed += armed.Length > 0 ? "  LRDY" : "LRDY";
            }

            string sensor = string.Empty;
            if (state.LaserTracking || state.LaserRanging)
            {
                sensor = state.LaserTracking
                    ? "LTD/R  LST  LTR"
                    : "LTD/R  LRF";
            }

            string firing = state.LaserFiring ? "LASE  LF" : string.Empty;
            string code = "CODE " + state.LaserCode;
            string inhibit = state.LaserInhibit
                ? "LASER INHIBIT"
                : string.Empty;
            float width = MeasureText(armed, font * 0.84f);
            width = Mathf.Max(width, MeasureText(sensor, font * 0.82f));
            width = Mathf.Max(width, MeasureText(firing, font * 0.82f));
            width = Mathf.Max(width, MeasureText(code, font * 0.8f));
            width = Mathf.Max(width, MeasureText(inhibit, font * 0.78f));
            DrawGroupBoxRight(
                right,
                y,
                width + font * 1.4f,
                line * 5.2f + font * 0.5f,
                color);
            if (armed.Length > 0)
            {
                TextRight(armed, right, nextY, font * 0.84f, color);
                nextY += line;
            }

            if (sensor.Length > 0)
            {
                TextRight(sensor, right, nextY, font * 0.82f, color);
                nextY += line;
            }

            if (firing.Length > 0)
            {
                TextRight(firing, right, nextY, font * 0.82f, color);
                nextY += line;
            }

            TextRight(
                code,
                right,
                nextY,
                font * 0.8f,
                Dim(color, 0.9f));
            nextY += line;
            if (inhibit.Length > 0)
            {
                TextRight(
                    inhibit,
                    right,
                    nextY,
                    font * 0.78f,
                    new Color(1f, 0.5f, 0.25f, color.a));
            }
        }

        private void DrawSensorBlock(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color,
            float margin)
        {
            float x = margin;
            float y = size.y * 0.73f;
            float line = font * 0.98f;
            string sensor = state.Live
                ? "SENSOR SLAVED"
                : (state.Lost ? "SENSOR HOLD" : "SENSOR BORESIGHT");
            string stateLine = state.Snowplow
                ? "SNOWPLOW"
                : (state.GroundStabilized ? "GND STABILIZE" : string.Empty);
            string track = state.TrackValid
                ? "TRACK VALID"
                : (state.TrackLost ? "TRACK LOST" : "NO TRACK");
            float width = MeasureText(sensor, font * 0.84f);
            width = Mathf.Max(width, MeasureText(stateLine, font * 0.84f));
            width = Mathf.Max(width, MeasureText(track, font * 0.84f));
            DrawGroupBox(
                x,
                y,
                width + font * 1.4f,
                line * 2.8f + font * 0.5f,
                color);
            Text(sensor, x, y, font * 0.84f, Dim(color, 0.9f));
            if (stateLine.Length > 0)
            {
                Text(
                    stateLine,
                    x,
                    y + line,
                    font * 0.84f,
                    Dim(color, 0.9f));
            }

            Text(
                track,
                x,
                y + line * 2f,
                font * 0.84f,
                state.TrackLost
                    ? new Color(1f, 0.55f, 0.3f, color.a)
                    : Dim(color, 0.9f));
        }

        private void DrawCenterSymbols(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color,
            Camera camera,
            bool showText)
        {
            if (LineEnabled(settings, false, settings.ShowBankScale))
            {
                DrawBankScale(state, size, font, color);
            }

            if (LineEnabled(settings, true, settings.ShowReticle))
            {
                DrawLosReticle(size, font, color);
            }

            if (LineEnabled(settings, true, settings.ShowWaterline))
            {
                DrawWaterline(
                    state,
                    size,
                    font,
                    Dim(color, 0.82f),
                    camera);
            }

            if (LineEnabled(settings, true, settings.ShowFpm))
            {
                DrawFpm(state, size, font, color, camera);
            }

            if (settings.ShowNavigation &&
                LineEnabled(settings, false, settings.ShowWptSymbol) &&
                state.HasWpt)
            {
                DrawWptSymbol(
                    state,
                    size,
                    font,
                    Dim(color, 0.85f),
                    camera,
                    showText);
            }

            if (settings.ShowNavigation &&
                LineEnabled(settings, false, settings.ShowSteering) &&
                state.HasWpt)
            {
                DrawSteeringCue(
                    state,
                    size,
                    font,
                    Dim(color, 0.55f));
            }

            if (settings.ShowTarget)
            {
                DrawTargetSymbols(
                    state,
                    settings,
                    size,
                    font,
                    color,
                    camera,
                    showText);
            }
        }

        private void DrawBankScale(
            HudState state,
            Vector2 size,
            float font,
            Color color)
        {
            Vector2 center = new Vector2(
                size.x * 0.5f,
                size.y * 0.16f);
            float radius = size.y * 0.045f;
            Color scale = Dim(color, 0.8f);
            DrawArc(center, radius, -150f, -30f, 20, 1f, scale);
            for (int value = -60; value <= 60; value += 10)
            {
                float angle = -90f + value;
                float rad = angle * Mathf.Deg2Rad;
                Vector2 outer = center + new Vector2(
                    Mathf.Cos(rad),
                    Mathf.Sin(rad)) * (radius + font * 0.22f);
                Vector2 inner = center + new Vector2(
                    Mathf.Cos(rad),
                    Mathf.Sin(rad)) * radius;
                DrawLine(inner, outer, 1f, scale);
            }

            float pointerAngle = (-90f + state.Bank) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(
                Mathf.Cos(pointerAngle),
                Mathf.Sin(pointerAngle));
            DrawLine(
                center + direction * (radius * 0.72f),
                center + direction * (radius * 1.2f),
                2f,
                color);
        }

        private void DrawLosReticle(
            Vector2 size,
            float font,
            Color color)
        {
            Vector2 center = new Vector2(
                size.x * 0.5f,
                size.y * 0.5f);
            float gap = font * 0.45f;
            float arm = font * 1.35f;
            DrawLine(
                new Vector2(center.x - arm, center.y),
                new Vector2(center.x - gap, center.y),
                1.5f,
                color);
            DrawLine(
                new Vector2(center.x + gap, center.y),
                new Vector2(center.x + arm, center.y),
                1.5f,
                color);
            DrawLine(
                new Vector2(center.x, center.y - arm),
                new Vector2(center.x, center.y - gap),
                1.5f,
                color);
            DrawLine(
                new Vector2(center.x, center.y + gap),
                new Vector2(center.x, center.y + arm),
                1.5f,
                color);
            DrawCircle(center, font * 0.28f, 12, 1f, color);
        }

        private void DrawWaterline(
            HudState state,
            Vector2 size,
            float font,
            Color color,
            Camera camera)
        {
            Vector3 world = state.PodPosition +
                            state.Forward * 10000f;

            Vector2 point;
            bool behind;
            if (!ProjectRaw(camera, world, size, out point, out behind) ||
                behind)
            {
                return;
            }

            if (point.x < 0f || point.x > size.x ||
                point.y < 0f || point.y > size.y)
            {
                return;
            }

            float width = font * 0.9f;
            DrawLine(
                new Vector2(point.x - width, point.y),
                new Vector2(point.x - width * 0.35f, point.y + width * 0.45f),
                1f,
                color);
            DrawLine(
                new Vector2(point.x - width * 0.35f, point.y + width * 0.45f),
                new Vector2(point.x, point.y - width * 0.25f),
                1f,
                color);
            DrawLine(
                new Vector2(point.x, point.y - width * 0.25f),
                new Vector2(point.x + width * 0.35f, point.y + width * 0.45f),
                1f,
                color);
            DrawLine(
                new Vector2(point.x + width * 0.35f, point.y + width * 0.45f),
                new Vector2(point.x + width, point.y),
                1f,
                color);
        }

        private void DrawFpm(
            HudState state,
            Vector2 size,
            float font,
            Color color,
            Camera camera)
        {
            float speed = state.Velocity.magnitude;
            if (speed < 0.5f)
            {
                return;
            }

            Vector3 world = state.PodPosition +
                            state.Velocity.normalized * 10000f;
            Vector2 point;
            bool behind;
            if (!ProjectRaw(camera, world, size, out point, out behind) ||
                behind ||
                point.x < 0f || point.x > size.x ||
                point.y < 0f || point.y > size.y)
            {
                return;
            }

            float radius = font * 0.45f;
            DrawCircle(point, radius, 12, 1.5f, color);
            DrawLine(
                new Vector2(point.x - radius * 2f, point.y),
                new Vector2(point.x - radius, point.y),
                1.5f,
                color);
            DrawLine(
                new Vector2(point.x + radius, point.y),
                new Vector2(point.x + radius * 2f, point.y),
                1.5f,
                color);
            DrawLine(
                new Vector2(point.x, point.y - radius),
                new Vector2(point.x, point.y - radius * 2f),
                1.5f,
                color);
        }

        private void DrawWptSymbol(
            HudState state,
            Vector2 size,
            float font,
            Color color,
            Camera camera,
            bool showText)
        {
            Vector2 point;
            bool behind;
            bool visible = ProjectRaw(
                camera,
                state.WptPosition,
                size,
                out point,
                out behind);
            if (!visible || behind)
            {
                if (behind && _activeSettings.ShowEdgeCues)
                {
                    DrawEdgeCue(
                        EdgeDirection(camera, state.WptPosition),
                        showText ? "W" : string.Empty,
                        state.WptRange,
                        size,
                        font,
                        color);
                }

                return;
            }

            if (point.x < 0f || point.x > size.x ||
                point.y < 0f || point.y > size.y)
            {
                if (_activeSettings.ShowEdgeCues)
                {
                    DrawEdgeCue(
                        new Vector2(
                            point.x - size.x * 0.5f,
                            point.y - size.y * 0.5f).normalized,
                        showText ? "W" : string.Empty,
                        state.WptRange,
                        size,
                        font,
                        color);
                }

                return;
            }

            DrawDiamond(point, font * 0.5f, 1.5f, color);
            if (showText)
            {
                TextCentered(
                    "W",
                    point.x,
                    point.y + font * 0.65f,
                    font * 0.7f,
                    color);
            }
        }

        private void DrawSteeringCue(
            HudState state,
            Vector2 size,
            float font,
            Color color)
        {
            float delta = Mathf.DeltaAngle(state.Heading, state.WptBearing);
            float x = size.x * 0.5f +
                      Mathf.Clamp(delta, -45f, 45f) * (size.x / 90f);
            DrawLine(
                new Vector2(x, size.y * 0.88f),
                new Vector2(x, size.y * 0.58f),
                1f,
                color);
            DrawDiamond(
                new Vector2(x, size.y * 0.58f),
                font * 0.24f,
                1f,
                color);
        }

        private void DrawTargetSymbols(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color,
            Camera camera,
            bool showText)
        {
            LastTargetProjected = false;
            LastTargetOnScreen = false;
            LastTargetBehind = false;
            LastTargetScreenPoint = Vector2.zero;

            if (!state.HasTarget)
            {
                // The TD is targeting state, not a HUD line. Keep the selected
                // cursor visible at the pod line of sight even with no lock.
                DrawTdCursor(
                    new Vector2(size.x * 0.5f, size.y * 0.5f),
                    font * 2.4f,
                    settings,
                    font,
                    Dim(color, 0.55f),
                    "LOS");
                return;
            }

            Vector2 point;
            bool behind;
            bool visible = ProjectRaw(
                camera,
                state.TargetPosition,
                size,
                out point,
                out behind);
            LastTargetProjected = visible;
            LastTargetBehind = behind;
            LastTargetScreenPoint = point;

            float angular = 2f * Mathf.Atan(
                state.TargetRadius /
                Mathf.Max(state.TargetRange, 1f)) * Mathf.Rad2Deg;
            float boxSize = settings.FixedSymbology
                ? font * 3.4f
                : Mathf.Clamp(
                    angular / Mathf.Max(state.CameraFov, 1f) * size.y,
                    font * 1.8f,
                    size.y * 0.36f);
            bool onScreen = visible &&
                            !behind &&
                            point.x > 0f && point.x < size.x &&
                            point.y > 0f && point.y < size.y;
            LastTargetOnScreen = onScreen;

            DrawSecondaryTargets(
                state,
                settings,
                size,
                font,
                color,
                camera,
                showText);

            Color drawColor = state.Lost
                ? new Color(1f, 0.62f, 0.3f, color.a)
                : color;
            if (!onScreen)
            {
                // The primary TD always gets a locator, independent of the
                // general edge-cue setting, so it can never vanish off-panel.
                Vector2 direction = behind || !visible
                    ? EdgeDirection(camera, state.TargetPosition)
                    : new Vector2(
                        point.x - size.x * 0.5f,
                        point.y - size.y * 0.5f).normalized;
                DrawEdgeCue(
                    direction,
                    state.Lost
                        ? (state.TrackMode == PodTrackMode.Area
                            ? "AREA"
                            : "INR")
                        : "TD",
                    state.TargetRange,
                    size,
                    font,
                    drawColor);
                return;
            }

            if (!settings.PrimaryContourActive)
            {
                string lockState = state.Lost
                    ? (state.TrackMode == PodTrackMode.Area
                        ? "AREA"
                        : "INR")
                    : "LOCK";
                DrawTdCursor(
                    point,
                    boxSize,
                    settings,
                    font,
                    drawColor,
                    showText ? "TD" : string.Empty,
                    -1,
                    state.TargetRange,
                    state.TargetBearing,
                    state.TargetClass,
                    state.Lost,
                    lockState);
            }

            if (settings.AimpointOffsetRight != 0f ||
                settings.AimpointOffsetUp != 0f)
            {
                Vector3 offsetWorld = state.TargetPosition +
                                      Vector3.right *
                                      settings.AimpointOffsetRight +
                                      Vector3.up *
                                      settings.AimpointOffsetUp;
                Vector2 offsetPoint;
                bool offsetBehind;
                if (ProjectRaw(
                        camera,
                        offsetWorld,
                        size,
                        out offsetPoint,
                        out offsetBehind) &&
                    !offsetBehind)
                {
                    DrawLine(
                        new Vector2(
                            offsetPoint.x - font * 0.55f,
                            offsetPoint.y),
                        new Vector2(
                            offsetPoint.x + font * 0.55f,
                            offsetPoint.y),
                        1f,
                        Dim(color, 0.8f));
                    DrawLine(
                        new Vector2(
                            offsetPoint.x,
                            offsetPoint.y - font * 0.55f),
                        new Vector2(
                            offsetPoint.x,
                            offsetPoint.y + font * 0.55f),
                        1f,
                        Dim(color, 0.8f));
                }
            }
        }

        public void DrawTdPreview(Rect rect, PodHudSettings settings)
        {
            if (rect.width < 80f || rect.height < 80f)
            {
                return;
            }

            EnsureFont();
            PodHudSettings preview = settings;
            preview.TdOpacity = 1f;
            preview.LineOpacity = 1f;
            preview.TdLineThickness = Mathf.Max(
                2.2f,
                settings.TdLineThickness);
            preview.TdGateSize = Mathf.Max(
                1.15f,
                settings.TdGateSize);
            _activeSettings = preview;
            Color previous = GUI.color;
            GUI.BeginGroup(rect);
            try
            {
                FillRect(
                    new Rect(0f, 0f, rect.width, rect.height),
                    new Color(0.025f, 0.03f, 0.025f, 1f));
                Color grid = new Color(
                    settings.Color.r,
                    settings.Color.g,
                    settings.Color.b,
                    0.18f);
                for (int i = 1; i < 4; i++)
                {
                    float x = rect.width * i / 4f;
                    float y = rect.height * i / 4f;
                    DrawLine(
                        new Vector2(x, 0f),
                        new Vector2(x, rect.height),
                        1f,
                        grid);
                    DrawLine(
                        new Vector2(0f, y),
                        new Vector2(rect.width, y),
                        1f,
                        grid);
                }

                float font = Mathf.Clamp(
                    rect.height * 0.045f,
                    12f,
                    26f);
                _activeFont = font;
                Color color = Color.Lerp(
                    settings.Color,
                    Color.white,
                    0.25f);
                color.a = 1f;
                Color border = new Color(
                    settings.Color.r,
                    settings.Color.g,
                    settings.Color.b,
                    0.55f);
                FillRect(new Rect(0f, 0f, rect.width, 1.5f), border);
                FillRect(
                    new Rect(0f, rect.height - 1.5f, rect.width, 1.5f),
                    border);
                FillRect(new Rect(0f, 0f, 1.5f, rect.height), border);
                FillRect(
                    new Rect(rect.width - 1.5f, 0f, 1.5f, rect.height),
                    border);

                Vector2 selected = new Vector2(
                    rect.width * 0.43f,
                    rect.height * 0.48f);
                DrawBracketBox(
                    selected,
                    font * 4.4f,
                    font * 1.5f,
                    Mathf.Max(2f, settings.TdLineThickness),
                    color);
                TextCentered(
                    "CONTOUR",
                    selected.x,
                    selected.y + font * 3.5f,
                    font * 0.7f,
                    Dim(color, 0.85f));

                DrawTdCursor(
                    new Vector2(
                        rect.width * 0.24f,
                        rect.height * 0.36f),
                    font * 2.2f,
                    preview,
                    font,
                    Dim(color, 0.92f),
                    "1",
                    0,
                    1800f,
                    45f,
                    "AIR",
                    false,
                    "LOCK");
                DrawTdCursor(
                    new Vector2(
                        rect.width * 0.73f,
                        rect.height * 0.68f),
                    font * 2.2f,
                    preview,
                    font,
                    settings.TdLostColor,
                    "2",
                    1,
                    3200f,
                    120f,
                    "GND",
                    true,
                    "LOST");

                TextCentered(
                    "Selected target: contour only",
                    rect.width * 0.5f,
                    rect.height - font * 1.4f,
                    font * 0.62f,
                    Dim(color, 0.72f));
            }
            finally
            {
                GUI.EndGroup();
                GUI.color = previous;
            }
        }

        private void DrawTdCursor(
            Vector2 point,
            float boxSize,
            PodHudSettings settings,
            float font,
            Color color,
            string label)
        {
            DrawTdCursor(
                point,
                boxSize,
                settings,
                font,
                color,
                label,
                -1,
                0f,
                0f,
                string.Empty,
                false,
                string.Empty);
        }

        private void DrawTdCursor(
            Vector2 point,
            float boxSize,
            PodHudSettings settings,
            float font,
            Color color,
            string label,
            int secondaryIndex,
            float range,
            float bearing,
            string className,
            bool lost,
            string lockState)
        {
            Color drawColor = lost ? settings.TdLostColor : color;
            drawColor.a *= Mathf.Clamp01(settings.TdOpacity);
            float scale = Mathf.Max(0.4f, settings.TdCursorScale);
            float size = Mathf.Max(
                font * 1.5f,
                boxSize * 0.5f) * scale;
            float line = Mathf.Max(1f, settings.TdLineThickness);
            switch (settings.TdCursorStyle)
            {
                case PodTdCursorStyle.Marker:
                    if (settings.TdTexture != null)
                    {
                        float height = size * 2f;
                        float width = height *
                                      Mathf.Clamp(
                                          settings.TdAspect,
                                          0.1f,
                                          10f);
                        Color previous = GUI.color;
                        GUI.color = settings.TdUseTargetColor
                            ? drawColor
                            : Color.white;
                        GUI.DrawTexture(
                            new Rect(
                                point.x - width * 0.5f,
                                point.y - height * 0.5f,
                                width,
                                height),
                            settings.TdTexture,
                            ScaleMode.StretchToFill,
                            true);
                        GUI.color = previous;
                    }
                    else
                    {
                        DrawDiamond(point, size, line, drawColor);
                        DrawCircle(point, size * 0.12f, 10, line, drawColor);
                    }
                    break;

                case PodTdCursorStyle.Designator:
                    DrawDesignator(
                        point,
                        size,
                        settings,
                        font,
                        drawColor,
                        line,
                        label,
                        secondaryIndex,
                        range,
                        bearing,
                        className,
                        lost,
                        lockState);
                    break;

                case PodTdCursorStyle.Circle:
                    DrawCircle(point, size, 20, line, drawColor);
                    DrawCircle(point, size * 0.12f, 10, line, drawColor);
                    break;

                case PodTdCursorStyle.Bracket:
                    DrawBracketBox(
                        point,
                        size * 1.8f,
                        size * 0.55f,
                        line,
                        drawColor);
                    DrawCircle(point, size * 0.12f, 10, 1f, drawColor);
                    break;

                case PodTdCursorStyle.Chevron:
                    DrawLine(
                        new Vector2(point.x - size, point.y - size * 0.6f),
                        new Vector2(point.x, point.y + size * 0.15f),
                        line,
                        drawColor);
                    DrawLine(
                        new Vector2(point.x, point.y + size * 0.15f),
                        new Vector2(point.x + size, point.y - size * 0.6f),
                        line,
                        drawColor);
                    DrawCircle(point, size * 0.12f, 10, line, drawColor);
                    break;

                case PodTdCursorStyle.Crosshair:
                    DrawLine(
                        new Vector2(point.x - size, point.y),
                        new Vector2(point.x - size * 0.3f, point.y),
                        line,
                        drawColor);
                    DrawLine(
                        new Vector2(point.x + size * 0.3f, point.y),
                        new Vector2(point.x + size, point.y),
                        line,
                        drawColor);
                    DrawLine(
                        new Vector2(point.x, point.y - size),
                        new Vector2(point.x, point.y - size * 0.3f),
                        line,
                        drawColor);
                    DrawLine(
                        new Vector2(point.x, point.y + size * 0.3f),
                        new Vector2(point.x, point.y + size),
                        line,
                        drawColor);
                    DrawCircle(point, size * 0.45f, 16, 1f, drawColor);
                    break;

                default:
                    DrawDiamond(point, size, line, drawColor);
                    DrawCircle(point, size * 0.12f, 10, 1f, drawColor);
                    break;
            }

            if (settings.TdCursorStyle != PodTdCursorStyle.Designator &&
                settings.TdShowLabel &&
                !string.IsNullOrEmpty(label))
            {
                TextCentered(
                    label,
                    point.x,
                    point.y - size - font * 1.05f,
                    font * 0.78f,
                    drawColor);
            }
        }

        private void DrawDesignator(
            Vector2 point,
            float size,
            PodHudSettings settings,
            float font,
            Color color,
            float line,
            string label,
            int secondaryIndex,
            float range,
            float bearing,
            string className,
            bool lost,
            string lockState)
        {
            float gate = Mathf.Max(
                size * 1.55f,
                font * 2.2f) * Mathf.Max(0.5f, settings.TdGateSize);
            float corner = gate *
                           Mathf.Clamp(settings.TdCornerLength, 0.1f, 1f);
            float gap = gate *
                        Mathf.Clamp(settings.TdGap, 0.05f, 0.7f);

            if (settings.TdShowGate)
            {
                DrawDesignatorGate(point, gate, corner, line, color);
            }

            if (settings.TdShowCrosshair)
            {
                DrawLine(
                    new Vector2(point.x - gate * 0.92f, point.y),
                    new Vector2(point.x - gap, point.y),
                    line,
                    color);
                DrawLine(
                    new Vector2(point.x + gap, point.y),
                    new Vector2(point.x + gate * 0.92f, point.y),
                    line,
                    color);
                DrawLine(
                    new Vector2(point.x, point.y - gate * 0.92f),
                    new Vector2(point.x, point.y - gap),
                    line,
                    color);
                DrawLine(
                    new Vector2(point.x, point.y + gap),
                    new Vector2(point.x, point.y + gate * 0.92f),
                    line,
                    color);
            }

            if (settings.TdShowCenterDot)
            {
                DrawCircle(
                    point,
                    Mathf.Max(1.5f, gate * settings.TdDotSize * 0.45f),
                    14,
                    Mathf.Max(1f, line * 0.8f),
                    color);
            }

            if (settings.TdShowCornerTicks)
            {
                for (int i = 0; i < 4; i++)
                {
                    float degrees = i * 90f;
                    Vector2 inner = PointOnCircle(
                        point,
                        gate * 1.0f,
                        degrees);
                    Vector2 outer = PointOnCircle(
                        point,
                        gate * 1.12f,
                        degrees);
                    DrawLine(inner, outer, line * 0.8f, color);
                }
            }

            if (settings.TdShowLabel &&
                !string.IsNullOrEmpty(label))
            {
                TextCentered(
                    label,
                    point.x,
                    point.y - gate - font * 0.95f,
                    font * 0.78f,
                    color);
            }

            int textLine = 0;
            if (settings.TdShowLockState &&
                !string.IsNullOrEmpty(lockState) &&
                (secondaryIndex < 0 || lost))
            {
                DrawDesignatorText(
                    lockState,
                    point,
                    gate,
                    font,
                    color,
                    textLine++);
            }

            if (settings.TdShowRange &&
                range > 0.1f)
            {
                DrawDesignatorText(
                    "R " + range.ToString("0") + "m",
                    point,
                    gate,
                    font,
                    color,
                    textLine++);
            }

            if (settings.TdShowBearing)
            {
                DrawDesignatorText(
                    "B " + Mathf.RoundToInt(
                        Mathf.Repeat(bearing, 360f)).ToString("000"),
                    point,
                    gate,
                    font,
                    color,
                    textLine++);
            }

            if (settings.TdShowClass &&
                !string.IsNullOrEmpty(className))
            {
                DrawDesignatorText(
                    className,
                    point,
                    gate,
                    font,
                    color,
                    textLine);
            }
        }

        private void DrawDesignatorGate(
            Vector2 center,
            float gate,
            float corner,
            float line,
            Color color)
        {
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    Vector2 point = center + new Vector2(
                        sx * gate,
                        sy * gate);
                    DrawLine(
                        point,
                        point - new Vector2(sx * corner, 0f),
                        line,
                        color);
                    DrawLine(
                        point,
                        point - new Vector2(0f, sy * corner),
                        line,
                        color);
                }
            }
        }

        private void DrawDesignatorText(
            string text,
            Vector2 point,
            float gate,
            float font,
            Color color,
            int index)
        {
            TextCentered(
                text,
                point.x,
                point.y + gate + font * 0.8f + index * font * 0.72f,
                font * 0.62f,
                Dim(color, 0.82f));
        }

        private static Vector2 PointOnCircle(
            Vector2 center,
            float radius,
            float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return center + new Vector2(
                Mathf.Cos(radians),
                Mathf.Sin(radians)) * radius;
        }

        private void DrawSecondaryTargets(
            HudState state,
            PodHudSettings settings,
            Vector2 size,
            float font,
            Color color,
            Camera camera,
            bool showText)
        {
            if (state.Targets == null ||
                state.Targets.Length <= 1 ||
                !settings.ShowTargetList)
            {
                return;
            }

            int max = Mathf.Clamp(settings.TargetListMax, 1, 12);
            int drawn = 0;
            for (int i = 0; i < state.Targets.Length && drawn < max; i++)
            {
                PodTargetInfo info = state.Targets[i];
                if (info.IsPrimary)
                {
                    continue;
                }

                Vector2 point;
                bool behind;
                if (!ProjectRaw(
                        camera,
                        info.Position,
                        size,
                        out point,
                        out behind) ||
                    behind ||
                    point.x < 0f || point.x > size.x ||
                    point.y < 0f || point.y > size.y)
                {
                    continue;
                }

                float angular = 2f * Mathf.Atan(
                    info.Radius /
                    Mathf.Max(info.Range, 1f)) * Mathf.Rad2Deg;
                float boxSize = settings.FixedSymbology
                    ? font * 2.4f
                    : Mathf.Clamp(
                        angular / Mathf.Max(state.CameraFov, 1f) * size.y,
                        font * 1.2f,
                        size.y * 0.25f);
                boxSize *= Mathf.Clamp(
                    settings.TdSecondaryScale,
                    0.4f,
                    1.2f);
                Color secondary = info.Live
                    ? Dim(color, 0.85f)
                    : settings.TdLostColor;
                string label = showText &&
                               settings.TdShowSecondaryLabels
                    ? (i + 1).ToString()
                    : string.Empty;
                DrawTdCursor(
                    point,
                    boxSize,
                    settings,
                    font,
                    secondary,
                    label,
                    i,
                    info.Range,
                    info.Bearing,
                    info.ClassName,
                    !info.Live,
                    info.Live ? "LOCK" : "LOST");
                drawn++;
            }
        }

        private void DrawEdgeCue(
            Vector2 direction,
            string label,
            float range,
            Vector2 size,
            float font,
            Color color)
        {
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector2.up;
            }

            direction.Normalize();
            float halfW = size.x * 0.5f - size.x * 0.06f;
            float halfH = size.y * 0.5f - size.y * 0.06f;
            float scale = Mathf.Min(
                halfW / Mathf.Max(Mathf.Abs(direction.x), 0.001f),
                halfH / Mathf.Max(Mathf.Abs(direction.y), 0.001f));
            Vector2 point = size * 0.5f + direction * scale;
            DrawDiamond(point, font * 0.55f, 1.5f, color);
            if (!string.IsNullOrEmpty(label))
            {
                TextCentered(
                    label,
                    point.x,
                    point.y + font * 0.75f,
                    font * 0.68f,
                    color);
            }
        }

        private static Vector2 EdgeDirection(
            Camera camera,
            Vector3 world)
        {
            if (camera == null)
            {
                return Vector2.up;
            }

            Vector3 local = camera.transform.InverseTransformPoint(world);
            Vector2 direction = new Vector2(local.x, -local.y);
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector2.up;
            }

            return direction.normalized;
        }

        private static bool ProjectRaw(
            Camera camera,
            Vector3 world,
            Vector2 size,
            out Vector2 point,
            out bool behind)
        {
            point = Vector2.zero;
            behind = false;
            if (camera == null)
            {
                return false;
            }

            Vector3 viewport = camera.WorldToViewportPoint(world);
            behind = viewport.z <= 0.01f;
            point = new Vector2(
                viewport.x * size.x,
                (1f - viewport.y) * size.y);
            return !behind;
        }

        private void DrawLineTest(
            Vector2 size,
            float font,
            Color color)
        {
            Color test = Dim(color, 0.9f);
            float cx = size.x * 0.5f;
            float cy = size.y * 0.5f;
            DrawLine(
                new Vector2(cx - size.x * 0.25f, cy),
                new Vector2(cx + size.x * 0.25f, cy),
                2f,
                test);
            DrawLine(
                new Vector2(cx, cy - size.y * 0.25f),
                new Vector2(cx, cy + size.y * 0.25f),
                2f,
                test);
            DrawCircle(new Vector2(cx, cy), size.y * 0.18f, 32, 2f, test);
            DrawRect(
                Rect.MinMaxRect(
                    size.x * 0.08f,
                    size.y * 0.08f,
                    size.x * 0.92f,
                    size.y * 0.92f),
                2f,
                test);
            TextCentered(
                "POD LINE TEST",
                cx,
                cy - size.y * 0.30f,
                font,
                test);
            TextCentered(
                "w=" + size.x.ToString("0") +
                " h=" + size.y.ToString("0"),
                cx,
                cy + size.y * 0.26f,
                font * 0.8f,
                Dim(test, 0.8f));
        }

        private float MeasureText(string text, float glyphHeight)
        {
            return _font.Measure(
                text,
                glyphHeight,
                _activeSettings.FontStyle == PodHudFontStyle.Pixelated);
        }

        private void DrawGroupBoxRight(
            float right,
            float y,
            float width,
            float height,
            Color color)
        {
            DrawGroupBox(
                right - width,
                y,
                width,
                height,
                color);
        }

        private void DrawGroupBoxCentered(
            float centerX,
            float y,
            float width,
            float height,
            Color color)
        {
            DrawGroupBox(
                centerX - width * 0.5f,
                y,
                width,
                height,
                color);
        }

        private void DrawGroupBox(
            float x,
            float y,
            float width,
            float height,
            Color color)
        {
            if (_activeSettings.BoxStyle != PodHudBoxStyle.GroupPanels)
            {
                return;
            }

            Rect rect = new Rect(
                x - _activeFont * 0.35f,
                y - _activeFont * 0.22f,
                width,
                height);
            Color boxColor = _activeSettings.BoxColor;
            boxColor.a *= Mathf.Clamp01(_activeSettings.BoxOpacity);
            FillRect(rect, boxColor);
            if (_activeSettings.BoxBorder &&
                _activeSettings.LineMode != PodHudLineMode.None)
            {
                DrawRect(
                    rect,
                    1f,
                    Dim(color, 0.35f));
            }
        }

        private void DrawTextBackground(Rect rect, Color color)
        {
            if (_activeSettings.BoxStyle == PodHudBoxStyle.Off)
            {
                return;
            }

            Color boxColor = _activeSettings.BoxColor;
            boxColor.a *= Mathf.Clamp01(_activeSettings.BoxOpacity);
            FillRect(rect, boxColor);
            if (_activeSettings.BoxBorder &&
                _activeSettings.LineMode != PodHudLineMode.None)
            {
                DrawRect(rect, 1f, Dim(color, 0.28f));
            }
        }

        private void FillRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void DrawBracketBox(
            Vector2 center,
            float size,
            float corner,
            float thickness,
            Color color)
        {
            float half = size * 0.5f;
            float left = center.x - half;
            float right = center.x + half;
            float top = center.y - half;
            float bottom = center.y + half;
            DrawLine(new Vector2(left, top), new Vector2(left + corner, top), thickness, color);
            DrawLine(new Vector2(left, top), new Vector2(left, top + corner), thickness, color);
            DrawLine(new Vector2(right, top), new Vector2(right - corner, top), thickness, color);
            DrawLine(new Vector2(right, top), new Vector2(right, top + corner), thickness, color);
            DrawLine(new Vector2(left, bottom), new Vector2(left + corner, bottom), thickness, color);
            DrawLine(new Vector2(left, bottom), new Vector2(left, bottom - corner), thickness, color);
            DrawLine(new Vector2(right, bottom), new Vector2(right - corner, bottom), thickness, color);
            DrawLine(new Vector2(right, bottom), new Vector2(right, bottom - corner), thickness, color);
        }

        private void DrawDiamond(
            Vector2 center,
            float size,
            float thickness,
            Color color)
        {
            DrawLine(
                new Vector2(center.x, center.y - size),
                new Vector2(center.x + size, center.y),
                thickness,
                color);
            DrawLine(
                new Vector2(center.x + size, center.y),
                new Vector2(center.x, center.y + size),
                thickness,
                color);
            DrawLine(
                new Vector2(center.x, center.y + size),
                new Vector2(center.x - size, center.y),
                thickness,
                color);
            DrawLine(
                new Vector2(center.x - size, center.y),
                new Vector2(center.x, center.y - size),
                thickness,
                color);
        }

        private void DrawRect(
            Rect rect,
            float thickness,
            Color color)
        {
            DrawLine(
                new Vector2(rect.xMin, rect.yMin),
                new Vector2(rect.xMax, rect.yMin),
                thickness,
                color);
            DrawLine(
                new Vector2(rect.xMax, rect.yMin),
                new Vector2(rect.xMax, rect.yMax),
                thickness,
                color);
            DrawLine(
                new Vector2(rect.xMax, rect.yMax),
                new Vector2(rect.xMin, rect.yMax),
                thickness,
                color);
            DrawLine(
                new Vector2(rect.xMin, rect.yMax),
                new Vector2(rect.xMin, rect.yMin),
                thickness,
                color);
        }

        private void DrawLine(
            Vector2 from,
            Vector2 to,
            float thickness,
            Color color)
        {
            Vector2 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.01f)
            {
                return;
            }

            color.a *= Mathf.Clamp01(_activeSettings.LineOpacity);
            if (color.a <= 0.001f)
            {
                return;
            }

            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            GUI.color = color;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(angle, from);
            GUI.DrawTexture(
                new Rect(
                    from.x,
                    from.y - thickness * 0.5f,
                    length,
                    Mathf.Max(
                        1f,
                        thickness *
                        Mathf.Max(0.5f, _activeSettings.LineThickness))),
                Texture2D.whiteTexture);
            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }

        private void DrawCircle(
            Vector2 center,
            float radius,
            int segments,
            float thickness,
            Color color)
        {
            segments = Mathf.Max(4, segments);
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

        private void DrawArc(
            Vector2 center,
            float radius,
            float startDegrees,
            float endDegrees,
            int segments,
            float thickness,
            Color color)
        {
            segments = Mathf.Max(2, segments);
            float previousAngle = startDegrees * Mathf.Deg2Rad;
            Vector2 previous = center + new Vector2(
                Mathf.Cos(previousAngle),
                Mathf.Sin(previousAngle)) * radius;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = Mathf.Lerp(
                    startDegrees,
                    endDegrees,
                    t) * Mathf.Deg2Rad;
                Vector2 point = center + new Vector2(
                    Mathf.Cos(angle),
                    Mathf.Sin(angle)) * radius;
                DrawLine(previous, point, thickness, color);
                previous = point;
            }
        }

        private void Text(
            string text,
            float x,
            float y,
            float glyphHeight,
            Color color)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            bool pixelated =
                _activeSettings.FontStyle == PodHudFontStyle.Pixelated;
            if (_activeSettings.BoxStyle == PodHudBoxStyle.Text)
            {
                float width = _font.Measure(text, glyphHeight, pixelated);
                float padding = _activeFont *
                                Mathf.Max(0f, _activeSettings.BoxPadding);
                DrawTextBackground(
                    new Rect(
                        x - padding,
                        y - padding * 0.55f,
                        width + padding * 2f,
                        glyphHeight + padding * 1.1f),
                    color);
            }

            if (_activeSettings.TextShadow)
            {
                _font.Draw(
                    text,
                    x + _activeFont * 0.06f,
                    y + _activeFont * 0.06f,
                    glyphHeight,
                    new Color(0f, 0f, 0f, color.a * 0.72f),
                    pixelated);
            }

            _font.Draw(text, x, y, glyphHeight, color, pixelated);
        }

        private void TextRight(
            string text,
            float right,
            float y,
            float glyphHeight,
            Color color)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            bool pixelated =
                _activeSettings.FontStyle == PodHudFontStyle.Pixelated;
            float width = _font.Measure(text, glyphHeight, pixelated);
            Text(text, right - width, y, glyphHeight, color);
        }

        private void TextCentered(
            string text,
            float centerX,
            float y,
            float glyphHeight,
            Color color)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            bool pixelated =
                _activeSettings.FontStyle == PodHudFontStyle.Pixelated;
            float width = _font.Measure(text, glyphHeight, pixelated);
            Text(text, centerX - width * 0.5f, y, glyphHeight, color);
        }

        private static Color Dim(Color color, float multiplier)
        {
            color.a *= Mathf.Clamp01(multiplier);
            return color;
        }

        private static string ModeLabel(PodTrackMode mode)
        {
            switch (mode)
            {
                case PodTrackMode.Point:
                    return "POINT";
                case PodTrackMode.Area:
                    return "AREA";
                case PodTrackMode.Inertial:
                    return "INR";
                case PodTrackMode.LaserSpot:
                    return "LST";
                case PodTrackMode.LaserSearch:
                    return "LSS";
                default:
                    return "---";
            }
        }

        private static string FormatBearing(float value)
        {
            return Mathf.RoundToInt(
                Mathf.Repeat(value, 360f)).ToString("000");
        }

        private static string FormatRange(float meters, bool imperial)
        {
            if (imperial)
            {
                return (meters / 1852f).ToString("0.0");
            }

            return (meters / 1000f).ToString("0.0");
        }

        private static string FormatTime(float seconds)
        {
            if (seconds <= 0.01f || float.IsNaN(seconds))
            {
                return "--:--";
            }

            int total = Mathf.RoundToInt(seconds);
            int minutes = total / 60;
            int secs = total % 60;
            return minutes.ToString("0") + ":" + secs.ToString("00");
        }

        private static string FormatSigned(float value)
        {
            int rounded = Mathf.RoundToInt(value);
            return rounded >= 0
                ? "+" + rounded.ToString()
                : rounded.ToString();
        }

        private static string TrimLabel(string value, int max)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "---";
            }

            string trimmed = value.Trim();
            if (trimmed.Length <= max)
            {
                return trimmed;
            }

            return trimmed.Substring(0, Mathf.Max(1, max - 1)) + ".";
        }

        private static float SpeedOfSound(float altitudeMeters)
        {
            float temperature = 288.15f -
                                0.0065f *
                                Mathf.Clamp(altitudeMeters, 0f, 11000f);
            temperature = Mathf.Max(temperature, 216.65f);
            return Mathf.Sqrt(1.4f * 287.05f * temperature);
        }
    }
}
