using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal enum TurretMountKind
    {
        Nose,
        Ventral,
        Door,
        Unknown
    }

    internal struct TurretGimbalSettings
    {
        public bool Enabled;
        public string AircraftTokens;
        public bool ShowDoorGunners;
        public float LimitsWarningThreshold;
        public DualGunnerLayout DualGunnerLayout;
        public bool AimDiagnostics;
        public float AimErrorThreshold;
        public float AimStallSpeed;
    }

    internal sealed class TurretGimbalSnapshot
    {
        public const int MaxTurrets = 2;

        public int Count;
        public string BoxLabel = string.Empty;
        public readonly string[] Labels = new string[MaxTurrets];
        public readonly float[] Azimuth = new float[MaxTurrets];
        public readonly float[] Elevation = new float[MaxTurrets];
        public readonly float[] CommandedAzimuth = new float[MaxTurrets];
        public readonly float[] CommandedElevation = new float[MaxTurrets];
        public readonly float[] AzimuthLimitsMin = new float[MaxTurrets];
        public readonly float[] AzimuthLimitsMax = new float[MaxTurrets];
        public readonly float[] ElevationLimitsMin = new float[MaxTurrets];
        public readonly float[] ElevationLimitsMax = new float[MaxTurrets];
        public readonly bool[] FullTraverses = new bool[MaxTurrets];
        public readonly bool[] UsesFiringCone = new bool[MaxTurrets];
        public readonly float[] RawTraverseRange = new float[MaxTurrets];
        public readonly float[] RawMinElevation = new float[MaxTurrets];
        public readonly float[] RawMaxElevation = new float[MaxTurrets];
        public readonly float[] RawTraverseAngle = new float[MaxTurrets];
        public readonly float[] RawElevationAngle = new float[MaxTurrets];
        public readonly float[] AimError = new float[MaxTurrets];
        public readonly float[] CommandSpeed = new float[MaxTurrets];
        public readonly float[] TurretSpeed = new float[MaxTurrets];
        public readonly bool[] Stalled = new bool[MaxTurrets];
        public readonly bool[] Coincidence = new bool[MaxTurrets];
        public readonly bool[] Manual = new bool[MaxTurrets];
        public readonly string[] CommandSpace = new string[MaxTurrets];
        public readonly string[] LimitSource = new string[MaxTurrets];
        public readonly bool[] Limited = new bool[MaxTurrets];
        public readonly bool[] LimitedAzimuth = new bool[MaxTurrets];
        public readonly bool[] LimitedElevation = new bool[MaxTurrets];
        public float AzimuthMin;
        public float AzimuthMax;
        public float ElevationMin;
        public float ElevationMax;
        public bool FullTraverse;
        public bool LimitsActive;
        public bool AnyLimited;
        public int LimitedCount;

        public void Clear()
        {
            Count = 0;
            BoxLabel = string.Empty;
            LimitsActive = false;
            AnyLimited = false;
            LimitedCount = 0;
            for (int i = 0; i < MaxTurrets; i++)
            {
                Labels[i] = string.Empty;
                Azimuth[i] = 0f;
                Elevation[i] = 0f;
                CommandedAzimuth[i] = 0f;
                CommandedElevation[i] = 0f;
                AzimuthLimitsMin[i] = 0f;
                AzimuthLimitsMax[i] = 0f;
                ElevationLimitsMin[i] = 0f;
                ElevationLimitsMax[i] = 0f;
                FullTraverses[i] = false;
                UsesFiringCone[i] = false;
                RawTraverseRange[i] = 0f;
                RawMinElevation[i] = 0f;
                RawMaxElevation[i] = 0f;
                RawTraverseAngle[i] = 0f;
                RawElevationAngle[i] = 0f;
                AimError[i] = 0f;
                CommandSpeed[i] = 0f;
                TurretSpeed[i] = 0f;
                Stalled[i] = false;
                Coincidence[i] = false;
                Manual[i] = false;
                CommandSpace[i] = string.Empty;
                LimitSource[i] = string.Empty;
                Limited[i] = false;
                LimitedAzimuth[i] = false;
                LimitedElevation[i] = false;
            }
        }
    }

    internal sealed class TurretGimbalTracker
    {
        private const int MaxTurrets = TurretGimbalSnapshot.MaxTurrets;

        private static readonly FieldInfo MinElevationField = GetField("minElevation");
        private static readonly FieldInfo MaxElevationField = GetField("maxElevation");
        private static readonly FieldInfo TraverseAngleField = GetField("traverseAngle");
        private static readonly FieldInfo ElevationAngleField = GetField("elevationAngle");
        private static readonly FieldInfo StowedField = GetField("stowed");
        private static readonly FieldInfo FiringConesField = GetField("firingCones");
        private static readonly FieldInfo ManualVectorField = GetField("manualVector");
        private static readonly FieldInfo ManualField = GetField("manual");
        private static readonly FieldInfo ConeAngleField = typeof(FiringCone).GetField(
            "coneAngle",
            BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ConeExclusionField = typeof(FiringCone).GetField(
            "exclusion",
            BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly Vector4[] _aim = new Vector4[MaxTurrets];
        private readonly Vector4[] _actualAim = new Vector4[MaxTurrets];
        private readonly Vector4[] _meta = new Vector4[MaxTurrets];
        private readonly Vector4[] _azLimits = new Vector4[MaxTurrets];
        private readonly Vector4[] _elLimits = new Vector4[MaxTurrets];
        private readonly Vector4[] _limitedData = new Vector4[MaxTurrets];
        private readonly string[] _labels = new string[MaxTurrets];
        private readonly Vector3[] _previousCommandDirection = new Vector3[MaxTurrets];
        private readonly Vector3[] _previousActualDirection = new Vector3[MaxTurrets];
        private readonly bool[] _hasPreviousDirection = new bool[MaxTurrets];
        private readonly Dictionary<int, FiringEnvelope> _envelopes =
            new Dictionary<int, FiringEnvelope>();

        private sealed class FiringEnvelope
        {
            public bool Valid;
            public bool FullAzimuth;
            public float AzimuthMin;
            public float AzimuthMax;
            public float ElevationMin;
            public float ElevationMax;
            public bool Logged;
            public string Description = string.Empty;
        }

        public TurretGimbalSnapshot Snapshot { get; } = new TurretGimbalSnapshot();

        private string _lastSignature = string.Empty;
        private string _envelopeOwner = string.Empty;
        private string _directionSignature = string.Empty;
        private bool _reflectionWarningLogged;
        private bool _overflowWarningLogged;
        private readonly List<Turret> _turretScratch = new List<Turret>();
        private readonly StringBuilder _signatureBuilder =
            new StringBuilder(64);
        private Aircraft _turretAircraft;
        private WeaponStation _turretStation;
        private bool _turretShowDoor;
        private float _nextTurretScan;
        private bool _cleared;

        public void Reset()
        {
            _lastSignature = string.Empty;
            _directionSignature = string.Empty;
            _envelopes.Clear();
            _turretScratch.Clear();
            _turretAircraft = null;
            _turretStation = null;
            _nextTurretScan = 0f;
            _cleared = false;
            ResetDirectionHistory();
            Snapshot.Clear();
            Shader.SetGlobalFloat(PilotVisionGlobals.TurretCount, 0f);
            Shader.SetGlobalVector(PilotVisionGlobals.TurretBoxLabel, Vector4.zero);
        }

        public void UpdateGlobals(
            Aircraft aircraft,
            float blend,
            TurretGimbalSettings settings,
            Vector3 manualAimDirection,
            Action<string> log,
            Action<string> warning)
        {
            if (!settings.Enabled || blend <= 0.001f || aircraft == null)
            {
                Clear();
                return;
            }

            if (MinElevationField == null ||
                MaxElevationField == null ||
                TraverseAngleField == null ||
                ElevationAngleField == null)
            {
                if (!_reflectionWarningLogged)
                {
                    _reflectionWarningLogged = true;
                    if (warning != null)
                    {
                        warning(
                            "Turret gimbal: expected private Turret fields were not found. " +
                            "The gimbal display is disabled.");
                    }
                }

                Clear();
                return;
            }

            string unitName = aircraft.definition != null
                ? aircraft.definition.unitName
                : aircraft.unitName;
            if (!MatchesTokens(unitName, settings.AircraftTokens))
            {
                Clear();
                return;
            }

            CombatHUD hud = SceneSingleton<CombatHUD>.i;
            if (hud == null || hud.aircraft != aircraft)
            {
                Clear();
                return;
            }

            WeaponStation station = hud.GetWeaponStation();
            List<Turret> turrets = CollectTurrets(
                aircraft,
                station,
                settings.ShowDoorGunners);
            if (turrets.Count == 0)
            {
                Clear();
                ResetDirectionHistory();
                return;
            }

            _cleared = false;
            string turretSignature = BuildTurretSignature(turrets);
            if (!string.Equals(
                    turretSignature,
                    _directionSignature,
                    StringComparison.Ordinal))
            {
                _directionSignature = turretSignature;
                ResetDirectionHistory();
            }

            string envelopeOwner = (unitName ?? "unknown") + "|" +
                                   (station != null ? station.Number : -1) + "|" +
                                   turretSignature;
            if (envelopeOwner != _envelopeOwner)
            {
                _envelopeOwner = envelopeOwner;
                _envelopes.Clear();
            }

            int count = 0;
            int eligible = 0;
            int limitedCount = 0;
            float aggregateAzimuthMin = float.PositiveInfinity;
            float aggregateAzimuthMax = float.NegativeInfinity;
            float aggregateElevationMin = float.PositiveInfinity;
            float aggregateElevationMax = float.NegativeInfinity;
            bool aggregateFullTraverse = true;
            float warningThreshold = Mathf.Max(0.01f, settings.LimitsWarningThreshold);

            for (int i = 0; i < MaxTurrets; i++)
            {
                _aim[i] = Vector4.zero;
                _actualAim[i] = Vector4.zero;
                _meta[i] = Vector4.zero;
                _azLimits[i] = Vector4.zero;
                _elLimits[i] = Vector4.zero;
                _limitedData[i] = Vector4.zero;
                _labels[i] = string.Empty;
            }

            for (int i = 0; i < turrets.Count; i++)
            {
                Turret turret = turrets[i];
                if (turret == null || IsStowed(turret))
                {
                    continue;
                }

                Vector3 localPosition;
                TurretMountKind kind = Classify(turret, aircraft, out localPosition);
                if (kind == TurretMountKind.Door && !settings.ShowDoorGunners)
                {
                    continue;
                }

                eligible++;
                if (count >= MaxTurrets)
                {
                    continue;
                }

                FiringCone[] firingCones = GetFiringCones(turret);
                FiringEnvelope envelope = GetEnvelope(turret, firingCones);
                bool usesFiringCone = firingCones != null &&
                                      firingCones.Length > 0 &&
                                      envelope != null &&
                                      envelope.Valid;

                float traverseRange = Mathf.Max(0f, turret.GetTraverseRange());
                bool rawFull = traverseRange >= 359.5f;
                float rawMinElevation = ReadFloat(MinElevationField, turret, 0f);
                float rawMaxElevation = ReadFloat(MaxElevationField, turret, 0f);
                if (rawMaxElevation < rawMinElevation)
                {
                    float swap = rawMinElevation;
                    rawMinElevation = rawMaxElevation;
                    rawMaxElevation = swap;
                }

                bool mechanicalAzimuthValid = rawFull || traverseRange > 0.1f;
                bool mechanicalElevationValid =
                    rawMaxElevation > rawMinElevation + 0.01f;
                bool mechanicalValid =
                    mechanicalAzimuthValid && mechanicalElevationValid;
                bool useConeLimits =
                    usesFiringCone &&
                    (!envelope.FullAzimuth || !mechanicalValid);
                string limitSource = useConeLimits
                    ? "FiringCone"
                    : "Mechanical";

                float azimuthMin;
                float azimuthMax;
                float elevationMin;
                float elevationMax;
                bool full;
                if (useConeLimits)
                {
                    azimuthMin = envelope.AzimuthMin;
                    azimuthMax = envelope.AzimuthMax;
                    elevationMin = envelope.ElevationMin;
                    elevationMax = envelope.ElevationMax;
                    full = envelope.FullAzimuth;
                    if (elevationMax < elevationMin)
                    {
                        float swap = elevationMin;
                        elevationMin = elevationMax;
                        elevationMax = swap;
                    }
                }
                else
                {
                    full = rawFull;
                    azimuthMin = full ? 0f : -traverseRange;
                    azimuthMax = full ? 360f : traverseRange;
                    elevationMin = rawMinElevation;
                    elevationMax = rawMaxElevation;
                }

                float rawTraverseAngle = ReadFloat(
                    TraverseAngleField,
                    turret,
                    0f);
                float rawElevationAngle = ReadFloat(
                    ElevationAngleField,
                    turret,
                    0f);
                float actualAzimuth;
                if (full)
                {
                    actualAzimuth = Mathf.Repeat(rawTraverseAngle, 360f);
                }
                else
                {
                    float azimuthCenter =
                        (azimuthMin + azimuthMax) * 0.5f;
                    actualAzimuth = azimuthCenter +
                        Mathf.DeltaAngle(azimuthCenter, rawTraverseAngle);
                }

                float actualElevation = -rawElevationAngle;
                float azimuth = Mathf.Clamp(
                    actualAzimuth,
                    azimuthMin,
                    azimuthMax);
                float elevation = Mathf.Clamp(
                    actualElevation,
                    elevationMin,
                    elevationMax);

                bool manual = ReadBool(ManualField, turret, false);
                Vector3 actualDirection = GetActualDirection(turret);
                Vector3 commandDirection = ResolveCommandDirection(
                    turret,
                    aircraft,
                    manualAimDirection,
                    actualDirection,
                    out string commandSpace);

                EvaluateLimits(
                    turret,
                    useConeLimits,
                    firingCones,
                    envelope,
                    full,
                    azimuthMin,
                    azimuthMax,
                    elevationMin,
                    elevationMax,
                    commandDirection,
                    warningThreshold,
                    out bool limitedAzimuth,
                    out bool limitedElevation,
                    out float commandedAzimuth,
                    out float commandedElevation);
                bool limited = limitedAzimuth || limitedElevation;

                float aimError = 0f;
                if (actualDirection.sqrMagnitude > 0.000001f &&
                    commandDirection.sqrMagnitude > 0.000001f)
                {
                    aimError = Vector3.Angle(
                        actualDirection,
                        commandDirection);
                }

                float deltaTime = Mathf.Max(
                    Time.unscaledDeltaTime,
                    0.0001f);
                float commandSpeed = 0f;
                float turretSpeed = 0f;
                if (_hasPreviousDirection[count])
                {
                    commandSpeed = Vector3.Angle(
                        _previousCommandDirection[count],
                        commandDirection) / deltaTime;
                    turretSpeed = Vector3.Angle(
                        _previousActualDirection[count],
                        actualDirection) / deltaTime;
                }

                _previousCommandDirection[count] = commandDirection;
                _previousActualDirection[count] = actualDirection;
                _hasPreviousDirection[count] = true;

                float errorThreshold = Mathf.Max(
                    0.1f,
                    settings.AimErrorThreshold);
                float stallSpeed = Mathf.Max(
                    0.01f,
                    settings.AimStallSpeed);
                bool stalled =
                    settings.AimDiagnostics &&
                    limited &&
                    commandSpeed > stallSpeed &&
                    turretSpeed < stallSpeed &&
                    aimError > errorThreshold;
                bool coincidence =
                    settings.AimDiagnostics &&
                    aimError > errorThreshold &&
                    !limited;

                if (limited)
                {
                    limitedCount++;
                }

                _labels[count] = LabelFor(kind, localPosition, count);
                int metaFlags = (useConeLimits ? 1 : 0) | (full ? 2 : 0);
                _aim[count] = new Vector4(azimuth, elevation, 0f, 0f);
                _actualAim[count] = new Vector4(
                    actualAzimuth,
                    actualElevation,
                    0f,
                    0f);
                _meta[count] = new Vector4(
                    GlyphId(_labels[count][0]),
                    (float)kind,
                    localPosition.x,
                    metaFlags);
                _azLimits[count] = new Vector4(
                    azimuthMin,
                    azimuthMax,
                    full ? 1f : 0f,
                    useConeLimits ? 1f : 0f);
                _elLimits[count] = new Vector4(
                    elevationMin,
                    elevationMax,
                    0f,
                    useConeLimits ? 1f : 0f);
                _limitedData[count] = new Vector4(
                    limited ? 1f : 0f,
                    limitedAzimuth ? 1f : 0f,
                    limitedElevation ? 1f : 0f,
                    0f);

                Snapshot.Limited[count] = limited;
                Snapshot.LimitedAzimuth[count] = limitedAzimuth;
                Snapshot.LimitedElevation[count] = limitedElevation;
                Snapshot.CommandedAzimuth[count] = commandedAzimuth;
                Snapshot.CommandedElevation[count] = commandedElevation;
                Snapshot.AimError[count] = aimError;
                Snapshot.CommandSpeed[count] = commandSpeed;
                Snapshot.TurretSpeed[count] = turretSpeed;
                Snapshot.Stalled[count] = stalled;
                Snapshot.Coincidence[count] = coincidence;
                Snapshot.Manual[count] = manual;
                Snapshot.CommandSpace[count] = commandSpace;
                Snapshot.LimitSource[count] = limitSource;
                Snapshot.AzimuthLimitsMin[count] = azimuthMin;
                Snapshot.AzimuthLimitsMax[count] = azimuthMax;
                Snapshot.ElevationLimitsMin[count] = elevationMin;
                Snapshot.ElevationLimitsMax[count] = elevationMax;
                Snapshot.FullTraverses[count] = full;
                Snapshot.UsesFiringCone[count] = usesFiringCone;
                Snapshot.RawTraverseRange[count] = traverseRange;
                Snapshot.RawMinElevation[count] = rawMinElevation;
                Snapshot.RawMaxElevation[count] = rawMaxElevation;
                Snapshot.RawTraverseAngle[count] = rawTraverseAngle;
                Snapshot.RawElevationAngle[count] = rawElevationAngle;

                aggregateAzimuthMin = Mathf.Min(aggregateAzimuthMin, azimuthMin);
                aggregateAzimuthMax = Mathf.Max(aggregateAzimuthMax, azimuthMax);
                aggregateElevationMin = Mathf.Min(aggregateElevationMin, elevationMin);
                aggregateElevationMax = Mathf.Max(aggregateElevationMax, elevationMax);
                aggregateFullTraverse &= full;

                if (usesFiringCone && envelope != null && !envelope.Logged && log != null)
                {
                    envelope.Logged = true;
                    log("Turret gimbal envelope: " + envelope.Description);
                }

                count++;
            }

            if (eligible > MaxTurrets && !_overflowWarningLogged)
            {
                _overflowWarningLogged = true;
                if (warning != null)
                {
                    warning(
                        "Turret gimbal: the selected station has " + eligible +
                        " turrets; only the first " + MaxTurrets + " are shown.");
                }
            }

            if (count == 0)
            {
                Clear();
                return;
            }

            EnsureUniqueLabels(count);

            if (aggregateFullTraverse)
            {
                aggregateAzimuthMin = 0f;
                aggregateAzimuthMax = 360f;
            }

            Snapshot.Count = count;
            Snapshot.BoxLabel = BuildBoxLabelText(count);
            Snapshot.AzimuthMin = aggregateAzimuthMin;
            Snapshot.AzimuthMax = aggregateAzimuthMax;
            Snapshot.ElevationMin = aggregateElevationMin;
            Snapshot.ElevationMax = aggregateElevationMax;
            Snapshot.FullTraverse = aggregateFullTraverse;
            Snapshot.LimitedCount = limitedCount;
            Snapshot.AnyLimited = limitedCount > 0;
            Snapshot.LimitsActive = count > 1
                ? limitedCount == count
                : limitedCount > 0;
            for (int i = 0; i < count; i++)
            {
                Snapshot.Labels[i] = _labels[i];
                Snapshot.Azimuth[i] = _actualAim[i].x;
                Snapshot.Elevation[i] = _actualAim[i].y;
            }

            Shader.SetGlobalFloat(PilotVisionGlobals.TurretCount, count);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TurretLayout,
                (float)settings.DualGunnerLayout);
            Shader.SetGlobalVectorArray(PilotVisionGlobals.TurretAim, _aim);
            Shader.SetGlobalVectorArray(PilotVisionGlobals.TurretMeta, _meta);
            Shader.SetGlobalVectorArray(PilotVisionGlobals.TurretAzLimits, _azLimits);
            Shader.SetGlobalVectorArray(PilotVisionGlobals.TurretElLimits, _elLimits);
            Shader.SetGlobalVectorArray(PilotVisionGlobals.TurretLimited, _limitedData);
            Shader.SetGlobalVector(
                PilotVisionGlobals.TurretBoxLabel,
                BuildBoxLabel(count));

            string signature =
                (unitName ?? "unknown") + "|" + station.Number + "|" + count + "|" +
                _labels[0] + "|" + (count > 1 ? _labels[1] : string.Empty);
            if (signature != _lastSignature)
            {
                _lastSignature = signature;
                if (log != null)
                {
                    StringBuilder builder = new StringBuilder(160);
                    builder.Append("Turret gimbal: aircraft='");
                    builder.Append(unitName ?? "unknown");
                    builder.Append("' station=");
                    builder.Append(station.Number);
                    builder.Append(" turrets=");
                    builder.Append(count);
                    builder.Append(" labels=");
                    builder.Append(_labels[0]);
                    if (count > 1)
                    {
                        builder.Append('/');
                        builder.Append(_labels[1]);
                    }

                    builder.Append(" az=[");
                    builder.Append(_aim[0].x.ToString("0.0"));
                    if (count > 1)
                    {
                        builder.Append(", ");
                        builder.Append(_aim[1].x.ToString("0.0"));
                    }

                    builder.Append("] el=[");
                    builder.Append(_aim[0].y.ToString("0.0"));
                    if (count > 1)
                    {
                        builder.Append(", ");
                        builder.Append(_aim[1].y.ToString("0.0"));
                    }

                    builder.Append("] limits az=[");
                    builder.Append(aggregateAzimuthMin.ToString("0.0"));
                    builder.Append(", ");
                    builder.Append(aggregateAzimuthMax.ToString("0.0"));
                    builder.Append("] el=[");
                    builder.Append(aggregateElevationMin.ToString("0.0"));
                    builder.Append(", ");
                    builder.Append(aggregateElevationMax.ToString("0.0"));
                    builder.Append("] limited=");
                    builder.Append(limitedCount);
                    builder.Append('/');
                    builder.Append(count);
                    log(builder.ToString());
                }
            }
        }

        private List<Turret> CollectTurrets(
            Aircraft aircraft,
            WeaponStation station,
            bool showDoorGunners)
        {
            bool refresh =
                aircraft != _turretAircraft ||
                station != _turretStation ||
                showDoorGunners != _turretShowDoor ||
                Time.unscaledTime >= _nextTurretScan;
            if (!refresh)
            {
                return _turretScratch;
            }

            _turretAircraft = aircraft;
            _turretStation = station;
            _turretShowDoor = showDoorGunners;
            _nextTurretScan = Time.unscaledTime + 0.5f;
            _turretScratch.Clear();
            if (station != null && station.Turrets != null)
            {
                AddTurrets(
                    _turretScratch,
                    station.Turrets,
                    aircraft,
                    showDoorGunners);
            }

            Turret[] all = aircraft.GetComponentsInChildren<Turret>(true);
            AddTurrets(_turretScratch, all, aircraft, showDoorGunners);
            return _turretScratch;
        }

        private static void AddTurrets(
            List<Turret> result,
            IEnumerable<Turret> source,
            Aircraft aircraft,
            bool showDoorGunners)
        {
            if (source == null)
            {
                return;
            }

            foreach (Turret turret in source)
            {
                if (turret == null ||
                    IsStowed(turret) ||
                    !turret.enabled ||
                    !turret.gameObject.activeInHierarchy ||
                    result.Contains(turret))
                {
                    continue;
                }

                Vector3 localPosition;
                TurretMountKind kind = Classify(
                    turret,
                    aircraft,
                    out localPosition);
                if (kind == TurretMountKind.Door && !showDoorGunners)
                {
                    continue;
                }

                result.Add(turret);
            }
        }

        private string BuildTurretSignature(List<Turret> turrets)
        {
            StringBuilder builder = _signatureBuilder;
            builder.Clear();
            for (int i = 0; i < turrets.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(turrets[i].GetInstanceID());
            }

            return builder.ToString();
        }

        private void ResetDirectionHistory()
        {
            for (int i = 0; i < MaxTurrets; i++)
            {
                _previousCommandDirection[i] = Vector3.zero;
                _previousActualDirection[i] = Vector3.zero;
                _hasPreviousDirection[i] = false;
            }
        }

        private static Vector3 GetActualDirection(Turret turret)
        {
            try
            {
                Vector3 direction = turret.GetDirection();
                if (direction.sqrMagnitude > 0.000001f)
                {
                    return direction.normalized;
                }
            }
            catch
            {
            }

            return turret.transform.forward;
        }

        private static Vector3 ResolveCommandDirection(
            Turret turret,
            Aircraft aircraft,
            Vector3 cameraForward,
            Vector3 actualDirection,
            out string commandSpace)
        {
            bool manualMode = ReadBool(ManualField, turret, false);
            Vector3 manual = ReadVector(
                ManualVectorField,
                turret,
                Vector3.zero);
            if (manualMode && manual.sqrMagnitude > 0.000001f)
            {
                Vector3 world = manual.normalized;
                Transform parent = turret.transform.parent;
                Vector3[] candidates =
                {
                    world,
                    parent != null
                        ? parent.TransformDirection(manual).normalized
                        : world,
                    turret.transform.TransformDirection(manual).normalized,
                    aircraft != null
                        ? aircraft.transform.TransformDirection(manual).normalized
                        : world
                };
                string[] spaces =
                {
                    "manual-world",
                    "manual-parent",
                    "manual-turret",
                    "manual-aircraft"
                };
                int best = 0;
                float bestError = float.PositiveInfinity;
                for (int i = 0; i < candidates.Length; i++)
                {
                    if (candidates[i].sqrMagnitude < 0.000001f)
                    {
                        continue;
                    }

                    float error = actualDirection.sqrMagnitude > 0.000001f
                        ? Vector3.Angle(actualDirection, candidates[i])
                        : 0f;
                    if (error < bestError)
                    {
                        bestError = error;
                        best = i;
                    }
                }

                commandSpace = spaces[best];
                return candidates[best];
            }

            Unit target = turret.GetTarget();
            if (target != null)
            {
                Vector3 targetDirection =
                    target.transform.position - turret.transform.position;
                if (targetDirection.sqrMagnitude > 0.000001f)
                {
                    commandSpace = "target";
                    return targetDirection.normalized;
                }
            }

            Vector3 fallback = cameraForward;
            if (fallback.sqrMagnitude < 0.000001f)
            {
                fallback = aircraft != null
                    ? aircraft.transform.forward
                    : turret.transform.forward;
            }

            commandSpace = "camera";
            return fallback.normalized;
        }

        private static Vector3 ReadVector(
            FieldInfo field,
            object target,
            Vector3 fallback)
        {
            if (field == null || target == null)
            {
                return fallback;
            }

            try
            {
                object value = field.GetValue(target);
                return value is Vector3 vector ? vector : fallback;
            }
            catch
            {
                return fallback;
            }
        }

        private static void EvaluateLimits(
            Turret turret,
            bool useConeLimits,
            FiringCone[] firingCones,
            FiringEnvelope envelope,
            bool fullTraverse,
            float azimuthMin,
            float azimuthMax,
            float minElevation,
            float maxElevation,
            Vector3 commandDirection,
            float tolerance,
            out bool limitedAzimuth,
            out bool limitedElevation,
            out float commandedAzimuth,
            out float commandedElevation)
        {
            limitedAzimuth = false;
            limitedElevation = false;
            commandedAzimuth = 0f;
            commandedElevation = 0f;

            if (commandDirection.sqrMagnitude < 0.000001f)
            {
                return;
            }

            Transform reference = turret.transform.parent;
            Vector3 referenceLocal = reference != null
                ? reference.InverseTransformDirection(commandDirection)
                : commandDirection;
            commandedAzimuth = Mathf.Atan2(
                referenceLocal.x,
                referenceLocal.z) * Mathf.Rad2Deg;
            commandedElevation = Mathf.Atan2(
                referenceLocal.y,
                Mathf.Sqrt(
                    referenceLocal.x * referenceLocal.x +
                    referenceLocal.z * referenceLocal.z)) *
                Mathf.Rad2Deg;

            if (useConeLimits &&
                firingCones != null &&
                firingCones.Length > 0)
            {
                if (FiringConeChecker.VectorWithinFiringCones(
                        firingCones,
                        commandDirection,
                        out Vector3 clampedDirection))
                {
                    return;
                }

                Vector3 clampedLocal = reference != null
                    ? reference.InverseTransformDirection(clampedDirection)
                    : clampedDirection;
                float clampedAzimuth = Mathf.Atan2(
                    clampedLocal.x,
                    clampedLocal.z) * Mathf.Rad2Deg;
                float clampedElevation = Mathf.Atan2(
                    clampedLocal.y,
                    Mathf.Sqrt(
                        clampedLocal.x * clampedLocal.x +
                        clampedLocal.z * clampedLocal.z)) *
                    Mathf.Rad2Deg;

                limitedAzimuth = Mathf.Abs(
                    Mathf.DeltaAngle(
                        commandedAzimuth,
                        clampedAzimuth)) > tolerance;
                limitedElevation = Mathf.Abs(
                    commandedElevation -
                    clampedElevation) > tolerance;

                if (!limitedAzimuth &&
                    !limitedElevation &&
                    envelope != null &&
                    envelope.Valid)
                {
                    limitedAzimuth =
                        !fullTraverse &&
                        !AzimuthWithin(
                            commandedAzimuth,
                            azimuthMin - tolerance,
                            azimuthMax + tolerance);
                    limitedElevation =
                        commandedElevation <
                            minElevation - tolerance ||
                        commandedElevation >
                            maxElevation + tolerance;
                }

                return;
            }

            if (!fullTraverse)
            {
                limitedAzimuth = !AzimuthWithin(
                    commandedAzimuth,
                    azimuthMin - tolerance,
                    azimuthMax + tolerance);
            }

            if (maxElevation > minElevation + 0.01f)
            {
                limitedElevation =
                    commandedElevation > maxElevation + tolerance ||
                    commandedElevation < minElevation - tolerance;
            }
        }

        private static bool AzimuthWithin(float value, float min, float max)
        {
            if (max - min >= 359.5f)
            {
                return true;
            }

            float center = (min + max) * 0.5f;
            float signed = center + Mathf.DeltaAngle(center, value);
            if (min <= max)
            {
                return signed >= min && signed <= max;
            }

            return signed >= min || signed <= max;
        }

        private static FiringCone[] GetFiringCones(Turret turret)
        {
            if (FiringConesField == null || turret == null)
            {
                return null;
            }

            try
            {
                return FiringConesField.GetValue(turret) as FiringCone[];
            }
            catch
            {
                return null;
            }
        }

        private FiringEnvelope GetEnvelope(Turret turret, FiringCone[] firingCones)
        {
            if (turret == null || firingCones == null || firingCones.Length == 0)
            {
                return null;
            }

            int key = turret.GetInstanceID();
            FiringEnvelope cached;
            if (_envelopes.TryGetValue(key, out cached))
            {
                return cached;
            }

            FiringEnvelope envelope = BuildEnvelope(turret, firingCones);
            _envelopes[key] = envelope;
            return envelope;
        }

        private static FiringEnvelope BuildEnvelope(
            Turret turret,
            FiringCone[] firingCones)
        {
            Transform frame = turret.transform.parent != null
                ? turret.transform.parent
                : turret.transform;
            const int azimuthSteps = 180;
            const int elevationSteps = 90;
            const float azimuthStep = 2f;
            const float elevationStep = 2f;

            bool[] azimuthAllowed = new bool[azimuthSteps];
            bool[] elevationAllowed = new bool[elevationSteps];
            bool anyAllowed = false;

            for (int azimuthIndex = 0; azimuthIndex < azimuthSteps; azimuthIndex++)
            {
                float azimuth = -180f + azimuthIndex * azimuthStep;
                float azimuthRadians = azimuth * Mathf.Deg2Rad;
                float sinAzimuth = Mathf.Sin(azimuthRadians);
                float cosAzimuth = Mathf.Cos(azimuthRadians);

                for (int elevationIndex = 0; elevationIndex < elevationSteps; elevationIndex++)
                {
                    float elevation = -90f + elevationIndex * elevationStep;
                    float elevationRadians = elevation * Mathf.Deg2Rad;
                    float cosElevation = Mathf.Cos(elevationRadians);
                    Vector3 local = new Vector3(
                        sinAzimuth * cosElevation,
                        Mathf.Sin(elevationRadians),
                        cosAzimuth * cosElevation);
                    Vector3 world = frame.TransformDirection(local);

                    if (FiringConeChecker.VectorWithinFiringCones(
                            firingCones,
                            world,
                            out _))
                    {
                        anyAllowed = true;
                        azimuthAllowed[azimuthIndex] = true;
                        elevationAllowed[elevationIndex] = true;
                    }
                }
            }

            FiringEnvelope envelope = new FiringEnvelope
            {
                Valid = anyAllowed
            };

            if (!anyAllowed)
            {
                envelope.Description = "no allowed directions";
                return envelope;
            }

            int firstElevation = -1;
            int lastElevation = -1;
            for (int i = 0; i < elevationSteps; i++)
            {
                if (!elevationAllowed[i])
                {
                    continue;
                }

                if (firstElevation < 0)
                {
                    firstElevation = i;
                }

                lastElevation = i;
            }

            envelope.ElevationMin = -90f + firstElevation * elevationStep;
            envelope.ElevationMax = -90f + lastElevation * elevationStep;

            bool[] azimuth360 = new bool[360];
            for (int i = 0; i < azimuthSteps; i++)
            {
                if (!azimuthAllowed[i])
                {
                    continue;
                }

                int start = (i * (int)azimuthStep + 180 + 360) % 360;
                azimuth360[start] = true;
                azimuth360[(start + 1) % 360] = true;
            }

            int bestStart = -1;
            int bestLength = 0;
            for (int start = 0; start < 360; start++)
            {
                if (!azimuth360[start] ||
                    azimuth360[(start + 359) % 360])
                {
                    continue;
                }

                int length = 0;
                while (length < 360 && azimuth360[(start + length) % 360])
                {
                    length++;
                }

                if (length > bestLength)
                {
                    bestLength = length;
                    bestStart = start;
                }
            }

            if (bestStart < 0 || bestLength >= 359)
            {
                envelope.FullAzimuth = true;
                envelope.AzimuthMin = 0f;
                envelope.AzimuthMax = 360f;
            }
            else
            {
                int start = bestStart;
                int end = (bestStart + bestLength - 1) % 360;
                if (start <= end)
                {
                    envelope.AzimuthMin = start;
                    envelope.AzimuthMax = end;
                }
                else
                {
                    envelope.AzimuthMin = start - 360;
                    envelope.AzimuthMax = end;
                }
            }

            StringBuilder builder = new StringBuilder(160);
            builder.Append("az=[");
            builder.Append(envelope.AzimuthMin.ToString("0.0"));
            builder.Append(", ");
            builder.Append(envelope.AzimuthMax.ToString("0.0"));
            builder.Append("] el=[");
            builder.Append(envelope.ElevationMin.ToString("0.0"));
            builder.Append(", ");
            builder.Append(envelope.ElevationMax.ToString("0.0"));
            builder.Append("] full=");
            builder.Append(envelope.FullAzimuth ? "yes" : "no");
            builder.Append(" cones=");
            builder.Append(firingCones.Length);
            for (int i = 0; i < firingCones.Length; i++)
            {
                FiringCone cone = firingCones[i];
                if (cone == null)
                {
                    continue;
                }

                Vector3 local = frame.InverseTransformDirection(cone.GetDirection());
                float angle = ReadFloat(ConeAngleField, cone, 0f);
                bool exclusion = ReadBool(ConeExclusionField, cone, false);
                builder.Append(" [");
                builder.Append(local.x.ToString("0.0"));
                builder.Append(',');
                builder.Append(local.y.ToString("0.0"));
                builder.Append(',');
                builder.Append(local.z.ToString("0.0"));
                builder.Append(" a=");
                builder.Append(angle.ToString("0.0"));
                builder.Append(exclusion ? " ex]" : "]");
            }

            envelope.Description = builder.ToString();
            return envelope;
        }

        private static bool ReadBool(FieldInfo field, object target, bool fallback)
        {
            if (field == null || target == null)
            {
                return fallback;
            }

            try
            {
                object value = field.GetValue(target);
                return value is bool && (bool)value;
            }
            catch
            {
                return fallback;
            }
        }

        private void Clear()
        {
            if (_cleared)
            {
                return;
            }

            _cleared = true;
            _lastSignature = string.Empty;
            ResetDirectionHistory();
            Snapshot.Clear();
            Shader.SetGlobalFloat(PilotVisionGlobals.TurretCount, 0f);
            Shader.SetGlobalVector(PilotVisionGlobals.TurretBoxLabel, Vector4.zero);
            Shader.SetGlobalVectorArray(PilotVisionGlobals.TurretAzLimits, _azLimits);
            Shader.SetGlobalVectorArray(PilotVisionGlobals.TurretElLimits, _elLimits);
            Shader.SetGlobalVectorArray(PilotVisionGlobals.TurretLimited, _limitedData);
        }

        private void EnsureUniqueLabels(int count)
        {
            if (count < 2 || _labels[0] != _labels[1])
            {
                return;
            }

            if (_labels[0] == "L")
            {
                _labels[1] = "R";
            }
            else if (_labels[0] == "R")
            {
                _labels[1] = "L";
            }
            else
            {
                _labels[1] = "2";
            }

            _meta[1].x = GlyphId(_labels[1][0]);
        }

        private string BuildBoxLabelText(int count)
        {
            return count > 1
                ? _labels[0] + "/" + _labels[1]
                : _labels[0];
        }

        private Vector4 BuildBoxLabel(int count)
        {
            string text = BuildBoxLabelText(count);

            Vector4 result = Vector4.zero;
            int glyphs = Mathf.Min(text.Length, 3);
            if (glyphs > 0)
            {
                result.x = GlyphId(text[0]);
            }

            if (glyphs > 1)
            {
                result.y = GlyphId(text[1]);
            }

            if (glyphs > 2)
            {
                result.z = GlyphId(text[2]);
            }

            result.w = glyphs;
            return result;
        }

        private static TurretMountKind Classify(
            Turret turret,
            Aircraft aircraft,
            out Vector3 localPosition)
        {
            localPosition = aircraft.transform.InverseTransformPoint(turret.transform.position);
            string path = BuildHierarchyPath(turret.transform, aircraft.transform).ToLowerInvariant();
            if (path.Contains("ventral") || path.Contains("floor"))
            {
                return TurretMountKind.Ventral;
            }

            if (path.Contains("door") || path.Contains("window"))
            {
                return TurretMountKind.Door;
            }

            if (path.Contains("chin") || path.Contains("nose"))
            {
                return TurretMountKind.Nose;
            }

            if (Mathf.Abs(localPosition.x) > 0.6f && localPosition.z > 1f)
            {
                return TurretMountKind.Door;
            }

            if (localPosition.y < -2f)
            {
                return TurretMountKind.Ventral;
            }

            if (localPosition.z > 1.5f)
            {
                return TurretMountKind.Nose;
            }

            if (localPosition.y < -0.5f)
            {
                return TurretMountKind.Ventral;
            }

            return TurretMountKind.Unknown;
        }

        private static string LabelFor(
            TurretMountKind kind,
            Vector3 localPosition,
            int index)
        {
            switch (kind)
            {
                case TurretMountKind.Nose:
                    return "N";
                case TurretMountKind.Ventral:
                    return "V";
                case TurretMountKind.Door:
                    return localPosition.x < 0f ? "L" : "R";
                default:
                    return index == 0 ? "T" : (index + 1).ToString();
            }
        }

        private static string BuildHierarchyPath(
            Transform turretTransform,
            Transform aircraftTransform)
        {
            StringBuilder builder = new StringBuilder(96);
            Transform current = turretTransform;
            int guard = 0;
            while (current != null && current != aircraftTransform && guard++ < 20)
            {
                if (builder.Length > 0)
                {
                    builder.Append('/');
                }

                builder.Append(current.name);
                current = current.parent;
            }

            return builder.ToString();
        }

        private static bool IsStowed(Turret turret)
        {
            if (StowedField == null)
            {
                return false;
            }

            try
            {
                object value = StowedField.GetValue(turret);
                return value is bool && (bool)value;
            }
            catch
            {
                return false;
            }
        }

        private static float ReadFloat(FieldInfo field, object target, float fallback)
        {
            if (field == null || target == null)
            {
                return fallback;
            }

            try
            {
                object value = field.GetValue(target);
                return value is float ? (float)value : fallback;
            }
            catch
            {
                return fallback;
            }
        }

        private static bool MatchesTokens(string unitName, string tokens)
        {
            if (string.IsNullOrEmpty(tokens))
            {
                return true;
            }

            if (string.IsNullOrEmpty(unitName))
            {
                return false;
            }

            string[] parts = tokens.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string token = parts[i].Trim();
                if (token.Length > 0 &&
                    unitName.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static int GlyphId(char value)
        {
            if (value >= '0' && value <= '9')
            {
                return value - '0';
            }

            switch (value)
            {
                case '+':
                    return 10;
                case '-':
                    return 11;
                case '°':
                    return 12;
                case 'N':
                    return 13;
                case 'V':
                    return 14;
                case 'L':
                    return 15;
                case 'R':
                    return 16;
                case 'A':
                    return 17;
                case 'Z':
                    return 18;
                case 'E':
                    return 19;
                case 'M':
                    return 20;
                case 'T':
                    return 21;
                case 'D':
                    return 22;
                case '/':
                    return 23;
                case ' ':
                    return 24;
                case 'I':
                    return 25;
                case 'S':
                    return 26;
                default:
                    return 24;
            }
        }

        private static FieldInfo GetField(string name)
        {
            return typeof(Turret).GetField(
                name,
                BindingFlags.Instance | BindingFlags.NonPublic);
        }
    }
}
