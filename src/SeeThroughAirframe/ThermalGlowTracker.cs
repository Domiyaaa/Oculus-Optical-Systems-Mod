using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal enum ThermalUnitClass
    {
        Aircraft = 0,
        Ground = 1,
        Ship = 2,
        Effect = 3
    }

    internal enum ThermalSourceKind
    {
        Engine = 0,
        Body = 1,
        Flare = 2, // Reserved. No flare candidates are created.
        Muzzle = 3,
        Explosion = 4
    }

    internal struct ThermalGlowSettings
    {
        public bool Enabled;
        public float Intensity;
        public Color Color;
        public float RadiusScale;
        public float Softness;
        public float EngineHotspot;
        public float BodyHalo;
        public float ExplosionHalo;
        public float ThermalBloom;
        public float ThermalNoise;
        public int MaxSources;
        public float MaxRange;
        public float UpdateRate;
        public bool RequireLineOfSight;
        public bool Aircraft;
        public bool GroundVehicles;
        public bool Ships;
        public bool IncludeExplosions;
        public float AircraftBodyGlow;
        public float AircraftIRBodyGlow;
        public float GroundBodyGlow;
        public float ShipBodyGlow;
        public float GroundStrength;
        public float ShipStrength;
        public float GroundIdleHeat;
        public float GroundMovingHeat;
        public float GroundFiringHeat;
        public float ShipIdleHeat;
        public float ShipThrottleHeat;
        public float MuzzleHeat;
        public float BurningHeat;
        public float FiringHeatBuildRate;
        public float FiringHeatCoolRate;
        public float ExplosionHeat;
        public float ExplosionRadiusScale;
        public float ExplosionDuration;
        public bool ThermalContours;
        public Color ThermalContourColor;
        public float ThermalContourOpacity;
        public int ThermalContourBands;
        public float ThermalContourThickness;
    }

    internal sealed class ThermalSourceSnapshot
    {
        public string UnitName;
        public string UnitClass;
        public string Kind;
        public float Intensity;
        public float Distance;
        public float ScreenX;
        public float ScreenY;
        public float ScreenRadius;
        public bool Occluded;
        public bool Selected;

        public void Reset()
        {
            UnitName = string.Empty;
            UnitClass = string.Empty;
            Kind = string.Empty;
            Intensity = 0f;
            Distance = 0f;
            ScreenX = 0f;
            ScreenY = 0f;
            ScreenRadius = 0f;
            Occluded = false;
            Selected = false;
        }
    }

    internal sealed class ThermalGlowSnapshot
    {
        public const int MaxReportSources = 64;

        public int CandidateCount;
        public int SourceCount;
        public int VisibleCount;
        public int OccludedCount;
        public int ShownCount;
        public int MaskOnlySources;
        public int AircraftUnits;
        public int GroundUnits;
        public int ShipUnits;
        public int EffectUnits;
        public int UnitRegistryCount;
        public int LoadedUnitCount;
        public int TargetListCount;
        public int AircraftSources;
        public int GroundSources;
        public int ShipSources;
        public int EffectSources;
        public int EngineSources;
        public int BodySources;
        public int MuzzleSources;
        public int ExplosionSources;
        public int ClampedSources;
        public float MaxSourceScreenRadius;
        public float RebuildMs;
        public float VisibleMs;
        public int LosQueries;

        public readonly ThermalSourceSnapshot[] Sources =
            new ThermalSourceSnapshot[MaxReportSources];

        public ThermalGlowSnapshot()
        {
            for (int i = 0; i < Sources.Length; i++)
            {
                Sources[i] = new ThermalSourceSnapshot();
            }
        }

        public void Clear()
        {
            CandidateCount = 0;
            SourceCount = 0;
            VisibleCount = 0;
            OccludedCount = 0;
            ShownCount = 0;
            MaskOnlySources = 0;
            AircraftUnits = 0;
            GroundUnits = 0;
            ShipUnits = 0;
            EffectUnits = 0;
            UnitRegistryCount = 0;
            LoadedUnitCount = 0;
            TargetListCount = 0;
            AircraftSources = 0;
            GroundSources = 0;
            ShipSources = 0;
            EffectSources = 0;
            EngineSources = 0;
            BodySources = 0;
            MuzzleSources = 0;
            ExplosionSources = 0;
            ClampedSources = 0;
            MaxSourceScreenRadius = 0f;
            RebuildMs = 0f;
            VisibleMs = 0f;
            LosQueries = 0;
            for (int i = 0; i < Sources.Length; i++)
            {
                Sources[i].Reset();
            }
        }
    }

    internal sealed class ThermalGlowTracker
    {
        private const int MaxShaderSources = 32;
        private const int MaxCandidates = 96;
        private const float MaxHeat = 12f;

        private static readonly string[] UnitClassNames =
        {
            "Aircraft",
            "Ground",
            "Ship",
            "Effect"
        };

        private static readonly string[] SourceKindNames =
        {
            "Engine",
            "Body",
            "Flare",
            "Muzzle",
            "Explosion"
        };

        private static readonly FieldInfo UnitIRSourcesField =
            typeof(Unit).GetField(
                "IRSources",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);
        private static readonly FieldInfo FuelTankOnFireField =
            typeof(FuelTank).GetField(
                "onFire",
                BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ShockwaveYieldField =
            typeof(Shockwave).GetField(
                "yieldKilotons",
                BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ShockwaveBlastRadiusField =
            typeof(Shockwave).GetField(
                "blastRadius",
                BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ExplosionSoundsField =
            typeof(ExplosionAudio).GetField(
                "explosionSounds",
                BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ExplosionSoundYieldField =
            typeof(ExplosionAudio)
                .GetNestedType(
                    "ExplosionSound",
                    BindingFlags.Public | BindingFlags.NonPublic)
                ?.GetField("yield");

        private sealed class Candidate
        {
            public Unit Unit;
            public string Label;
            public Transform Anchor;
            public Vector3 LocalOffset;
            public ThermalUnitClass Class;
            public ThermalSourceKind Kind;
            public bool Burning;
            public float Intensity;
            public float WorldRadius;
            public Vector3 Position;
            public Vector3 Viewport;
            public float Distance;
            public float ScreenRadius;
            public float Priority;
            public bool Occluded;
            public bool Selected;
            public bool Clamped;

            public void Reset()
            {
                Unit = null;
                Label = string.Empty;
                Anchor = null;
                LocalOffset = Vector3.zero;
                Class = ThermalUnitClass.Aircraft;
                Kind = ThermalSourceKind.Engine;
                Burning = false;
                Intensity = 0f;
                WorldRadius = 1f;
                Position = Vector3.zero;
                Viewport = Vector3.zero;
                Distance = 0f;
                ScreenRadius = 0f;
                Priority = 0f;
                Occluded = false;
                Selected = false;
                Clamped = false;
            }
        }

        private sealed class ThermalAnchor
        {
            public Transform Transform;
            public Vector3 LocalOffset;
        }

        private sealed class LineOfSightCache
        {
            public bool Visible;
            public float NextCheck;
        }

        private sealed class FiringHeatState
        {
            public float Heat;
            public float LastTime;
        }

        private sealed class ExplosionState
        {
            public Transform Anchor;
            public float StartTime;
            public float Duration;
            public float Intensity;
            public float WorldRadius;
            public string Label;
        }

        private readonly List<Candidate> _candidatePool =
            new List<Candidate>(MaxCandidates);
        private readonly List<Candidate> _candidates =
            new List<Candidate>(MaxCandidates);
        private readonly List<Candidate> _pendingCandidates =
            new List<Candidate>(MaxCandidates);
        private readonly List<Candidate> _visibleCandidates =
            new List<Candidate>(MaxCandidates);
        private readonly List<Candidate> _reportCandidates =
            new List<Candidate>(MaxCandidates);
        private readonly Dictionary<int, ThermalAnchor> _engineAnchors =
            new Dictionary<int, ThermalAnchor>();
        private readonly Dictionary<int, FuelTank[]> _fuelTanks =
            new Dictionary<int, FuelTank[]>();
        private readonly Dictionary<int, List<IRSource>> _irSources =
            new Dictionary<int, List<IRSource>>();
        private readonly Dictionary<int, float> _unitSignatures =
            new Dictionary<int, float>();
        private readonly Dictionary<int, LineOfSightCache> _lineOfSight =
            new Dictionary<int, LineOfSightCache>();
        private readonly RaycastHit[] _losHits = new RaycastHit[32];
        private readonly Dictionary<int, FiringHeatState> _firingHeat =
            new Dictionary<int, FiringHeatState>();
        private readonly Dictionary<int, ExplosionState> _explosions =
            new Dictionary<int, ExplosionState>();
        private Shockwave[] _shockwaveCache;
        private ExplosionAudio[] _explosionAudioCache;
        private bool _cleared;
        private int _effectScanStep;
        private float _nextEffectScan;
        private float _nextIrSourceRefresh;
        private readonly HashSet<int> _aircraftUnits = new HashSet<int>();
        private readonly HashSet<int> _groundUnits = new HashSet<int>();
        private readonly HashSet<int> _shipUnits = new HashSet<int>();
        private readonly HashSet<int> _effectUnits = new HashSet<int>();
        private readonly HashSet<int> _activeExplosionIds = new HashSet<int>();
        private readonly List<int> _staleExplosionIds = new List<int>();
        public HashSet<int> SuppressedExplosionRoots;
        private readonly List<int> _staleFiringIds = new List<int>();
        private List<Unit> _rebuildUnits;
        private List<Unit> _rebuildTargets;
        private readonly HashSet<int> _unitIds = new HashSet<int>();
        private readonly Vector4[] _sourceData = new Vector4[MaxShaderSources];
        private readonly Vector4[] _sourceMetaData = new Vector4[MaxShaderSources];

        private List<Candidate> _candidateWriteTarget;
        private int _rebuildCursor;
        private int _rebuildTargetCursor;
        private bool _rebuildInProgress;
        private Aircraft _localAircraft;
        private float _nextRebuildTime;
        private int _candidateCursor;
        private int _losBudget;
        private int _losQueries;

        public ThermalGlowSnapshot Snapshot { get; } =
            new ThermalGlowSnapshot();

        public void CopyVisibleUnits(List<Unit> units)
        {
            if (units == null)
            {
                return;
            }

            units.Clear();
            for (int i = 0; i < _visibleCandidates.Count; i++)
            {
                Candidate candidate = _visibleCandidates[i];
                if (candidate == null || candidate.Unit == null)
                {
                    continue;
                }

                bool exists = false;
                for (int j = 0; j < units.Count; j++)
                {
                    if (ReferenceEquals(units[j], candidate.Unit))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    units.Add(candidate.Unit);
                }
            }
        }

        public float GetUnitIRIntensity(Unit unit)
        {
            List<IRSource> sources = GetIRSources(unit);
            if (sources == null)
            {
                return 0f;
            }

            float max = 0f;
            for (int i = 0; i < sources.Count; i++)
            {
                IRSource source = sources[i];
                if (source == null || source.flare)
                {
                    continue;
                }

                max = Mathf.Max(max, source.intensity);
            }

            return Mathf.Clamp(max, 0f, 12f);
        }

        // Full-airframe signature used by the thermal body mask. Aircraft
        // fall back to engine RPM, ships always synthesize a value from
        // speed/throttle, and burning units rise to BurningHeat. Unlike
        // GetUnitIRIntensity this does not depend on Unit.IRSources, so an
        // idle ship still has a visible hull signature.
        public float GetUnitSignature(Unit unit)
        {
            if (unit == null)
            {
                return 0f;
            }

            float value;
            if (_unitSignatures.TryGetValue(
                    unit.GetInstanceID(),
                    out value))
            {
                return Mathf.Clamp(value, 0f, MaxHeat);
            }

            return GetUnitIRIntensity(unit);
        }

        public void Reset()
        {
            Clear();
            _localAircraft = null;
            _engineAnchors.Clear();
            _fuelTanks.Clear();
            _irSources.Clear();
            _unitSignatures.Clear();
            _shockwaveCache = null;
            _explosionAudioCache = null;
            _effectScanStep = 0;
            _nextEffectScan = 0f;
            _nextIrSourceRefresh = 0f;
            _lineOfSight.Clear();
            _firingHeat.Clear();
            _explosions.Clear();
            _effectUnits.Clear();
            _activeExplosionIds.Clear();
            _staleExplosionIds.Clear();
            _staleFiringIds.Clear();
            _nextRebuildTime = 0f;
            _candidateCursor = 0;
        }

        public void Clear()
        {
            if (_cleared)
            {
                return;
            }

            _cleared = true;
            _rebuildInProgress = false;
            _candidateWriteTarget = null;
            _pendingCandidates.Clear();
            _rebuildUnits = null;
            _rebuildTargets = null;
            _rebuildCursor = 0;
            _rebuildTargetCursor = 0;
            _candidates.Clear();
            _visibleCandidates.Clear();
            _reportCandidates.Clear();
            Snapshot.Clear();
            Shader.SetGlobalFloat(PilotVisionGlobals.ThermalCount, 0f);
        }

        public void UpdateGlobals(
            Aircraft localAircraft,
            Camera camera,
            float blend,
            ThermalGlowSettings settings)
        {
            if (!settings.Enabled ||
                blend <= 0.001f ||
                camera == null)
            {
                Clear();
                return;
            }

            if (_localAircraft != localAircraft)
            {
                _localAircraft = localAircraft;
                _candidates.Clear();
                _pendingCandidates.Clear();
                _rebuildInProgress = false;
                _candidateWriteTarget = null;
                _rebuildUnits = null;
                _rebuildTargets = null;
                _rebuildCursor = 0;
                _rebuildTargetCursor = 0;
                _engineAnchors.Clear();
                _fuelTanks.Clear();
                _irSources.Clear();
                _unitSignatures.Clear();
                _shockwaveCache = null;
                _explosionAudioCache = null;
                _effectScanStep = 0;
                _nextEffectScan = 0f;
                _nextIrSourceRefresh = 0f;
                _lineOfSight.Clear();
                _firingHeat.Clear();
                _explosions.Clear();
                _effectUnits.Clear();
                _activeExplosionIds.Clear();
                _staleExplosionIds.Clear();
                _staleFiringIds.Clear();
                _nextRebuildTime = 0f;
            }

            _cleared = false;
            float now = Time.unscaledTime;
            if (now >= _nextIrSourceRefresh)
            {
                _nextIrSourceRefresh = now + 30f;
                _irSources.Clear();
            }

            if (settings.IncludeExplosions)
            {
                RefreshEffectCaches(now, settings);
            }

            long rebuildStart = Stopwatch.GetTimestamp();
            if (!_rebuildInProgress && now >= _nextRebuildTime)
            {
                BeginRebuild(localAircraft, settings);
            }

            if (_rebuildInProgress)
            {
                ContinueRebuild(settings);
            }

            Snapshot.RebuildMs = (float)(
                (Stopwatch.GetTimestamp() - rebuildStart) * 1000.0 /
                Stopwatch.Frequency);
            long visibleStart = Stopwatch.GetTimestamp();
            _losBudget = 4;
            _losQueries = 0;
            UpdateVisibleCandidates(camera, settings);
            Snapshot.VisibleMs = (float)(
                (Stopwatch.GetTimestamp() - visibleStart) * 1000.0 /
                Stopwatch.Frequency);
            Snapshot.LosQueries = _losQueries;
            ApplyGlobals();
        }

        private void BeginRebuild(
            Aircraft localAircraft,
            ThermalGlowSettings settings)
        {
            _candidateCursor = 0;
            _pendingCandidates.Clear();
            _candidateWriteTarget = _pendingCandidates;
            _rebuildInProgress = true;
            _aircraftUnits.Clear();
            _groundUnits.Clear();
            _shipUnits.Clear();
            _effectUnits.Clear();
            _unitIds.Clear();
            AddEffectSources(settings);

            _rebuildUnits = UnitRegistry.allUnits;
            Snapshot.UnitRegistryCount =
                _rebuildUnits != null ? _rebuildUnits.Count : 0;
            Snapshot.LoadedUnitCount = 0;
            Snapshot.TargetListCount = 0;

            if (_rebuildUnits == null || _rebuildUnits.Count == 0)
            {
                Unit[] loadedUnits =
                    UnityEngine.Object.FindObjectsByType<Unit>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Snapshot.LoadedUnitCount = loadedUnits.Length;
                _rebuildUnits = new List<Unit>(loadedUnits);
            }

            _rebuildTargets = null;
            if (localAircraft != null &&
                localAircraft.weaponManager != null)
            {
                _rebuildTargets =
                    localAircraft.weaponManager.GetTargetList();
                if (_rebuildTargets != null)
                {
                    Snapshot.TargetListCount = _rebuildTargets.Count;
                }
            }

            _rebuildCursor = 0;
            _rebuildTargetCursor = 0;
        }

        private void ContinueRebuild(ThermalGlowSettings settings)
        {
            const double budgetMs = 1.5;
            long started = Stopwatch.GetTimestamp();
            if (_rebuildUnits != null)
            {
                while (_rebuildCursor < _rebuildUnits.Count)
                {
                    ProcessUnit(_rebuildUnits[_rebuildCursor], settings);
                    _rebuildCursor++;
                    double elapsedMs =
                        (Stopwatch.GetTimestamp() - started) * 1000.0 /
                        Stopwatch.Frequency;
                    if (elapsedMs >= budgetMs &&
                        _rebuildCursor < _rebuildUnits.Count)
                    {
                        break;
                    }
                }

                if (_rebuildCursor < _rebuildUnits.Count)
                {
                    return;
                }
            }

            if (_rebuildTargets != null)
            {
                while (_rebuildTargetCursor < _rebuildTargets.Count)
                {
                    Unit unit = _rebuildTargets[_rebuildTargetCursor];
                    _rebuildTargetCursor++;
                    if (unit != null)
                    {
                        // ProcessUnit owns the _unitIds add. Pre-adding here
                        // caused every target-list-only unit to be rejected
                        // by the duplicate check inside ProcessUnit.
                        ProcessUnit(unit, settings);
                    }

                    double elapsedMs =
                        (Stopwatch.GetTimestamp() - started) * 1000.0 /
                        Stopwatch.Frequency;
                    if (elapsedMs >= budgetMs &&
                        _rebuildTargetCursor < _rebuildTargets.Count)
                    {
                        break;
                    }
                }

                if (_rebuildTargetCursor < _rebuildTargets.Count)
                {
                    return;
                }
            }

            CompleteRebuild(settings);
        }

        private void CompleteRebuild(ThermalGlowSettings settings)
        {
            _staleFiringIds.Clear();
            foreach (int id in _firingHeat.Keys)
            {
                if (!_groundUnits.Contains(id))
                {
                    _staleFiringIds.Add(id);
                }
            }

            for (int i = 0; i < _staleFiringIds.Count; i++)
            {
                _firingHeat.Remove(_staleFiringIds[i]);
            }

            _candidateWriteTarget = null;
            _candidates.Clear();
            _candidates.AddRange(_pendingCandidates);
            _pendingCandidates.Clear();
            _rebuildInProgress = false;
            _rebuildUnits = null;
            _rebuildTargets = null;
            _rebuildCursor = 0;
            _rebuildTargetCursor = 0;
            _nextRebuildTime = Time.unscaledTime + 1f / Mathf.Clamp(
                settings.UpdateRate / 3f,
                1f,
                10f);
        }

        private void ProcessUnit(
            Unit unit,
            ThermalGlowSettings settings)
        {
            if (unit == null ||
                unit == _localAircraft ||
                unit.transform == null ||
                !_unitIds.Add(unit.GetInstanceID()))
            {
                return;
            }

            Aircraft aircraft = unit as Aircraft;
            GroundVehicle ground = unit as GroundVehicle;
            Ship ship = unit as Ship;
            if (aircraft == null && ground == null && ship == null)
            {
                return;
            }

            Vector3 origin = _localAircraft != null
                ? _localAircraft.transform.position
                : unit.transform.position;
            float distance = Vector3.Distance(
                unit.transform.position,
                origin);
            if (distance > settings.MaxRange + unit.maxRadius)
            {
                return;
            }

            bool burning = IsBurning(unit);
            if (unit.disabled && !burning)
            {
                return;
            }

            if (aircraft != null)
            {
                if (!settings.Aircraft)
                {
                    return;
                }

                _aircraftUnits.Add(unit.GetInstanceID());
                AddAircraftSources(unit, aircraft, burning, settings);
            }
            else if (ground != null)
            {
                if (!settings.GroundVehicles)
                {
                    return;
                }

                _groundUnits.Add(unit.GetInstanceID());
                AddGroundSources(unit, ground, burning, settings);
            }
            else
            {
                if (!settings.Ships)
                {
                    return;
                }

                _shipUnits.Add(unit.GetInstanceID());
                AddShipSources(unit, ship, burning, settings);
            }

            AddMuzzleSources(unit, aircraft != null, settings);
        }

        private void AddAircraftSources(
            Unit unit,
            Aircraft aircraft,
            bool burning,
            ThermalGlowSettings settings)
        {
            float maxIntensity = 0f;
            List<IRSource> sources = GetIRSources(unit);
            if (sources != null)
            {
                for (int i = 0; i < sources.Count; i++)
                {
                    IRSource source = sources[i];
                    if (source == null || source.transform == null)
                    {
                        continue;
                    }

                    if (source.flare)
                    {
                        continue;
                    }

                    if (Vector3.Distance(
                            source.transform.position,
                            unit.transform.position) > 100f)
                    {
                        continue;
                    }

                    float intensity = Mathf.Clamp(
                        source.intensity,
                        0f,
                        MaxHeat);
                    if (intensity <= 0.05f)
                    {
                        continue;
                    }

                    maxIntensity = Mathf.Max(maxIntensity, intensity);
                    AddCandidate(
                        unit,
                        source.transform,
                        Vector3.zero,
                        ThermalUnitClass.Aircraft,
                        ThermalSourceKind.Engine,
                        burning,
                        intensity,
                        Mathf.Max(1f, unit.maxRadius * 0.07f));
                }
            }

            if (maxIntensity <= 0.05f &&
                aircraft.engines != null)
            {
                for (int i = 0; i < aircraft.engines.Count; i++)
                {
                    IEngine engine = aircraft.engines[i];
                    if (engine == null || engine.transform == null)
                    {
                        continue;
                    }

                    float rpm = Mathf.Clamp01(engine.GetRPMRatio());
                    float intensity = Mathf.Lerp(1f, 9f, rpm);
                    if (intensity <= 0.05f)
                    {
                        continue;
                    }

                    maxIntensity = Mathf.Max(maxIntensity, intensity);
                    AddCandidate(
                        unit,
                        engine.transform,
                        Vector3.zero,
                        ThermalUnitClass.Aircraft,
                        ThermalSourceKind.Engine,
                        burning,
                        intensity,
                        Mathf.Max(1f, unit.maxRadius * 0.07f));
                }
            }

            if (burning)
            {
                maxIntensity = Mathf.Max(maxIntensity, settings.BurningHeat);
            }

            if (maxIntensity <= 0.05f)
            {
                // Cold or engine-less aircraft still need a body candidate
                // so the mesh silhouette can render. The mask applies its
                // own low-heat floor.
                maxIntensity = 0.5f;
            }

            if (maxIntensity > 0.05f)
            {
                _unitSignatures[unit.GetInstanceID()] =
                    Mathf.Clamp(maxIntensity, 0f, MaxHeat);
            }

            if ((settings.AircraftBodyGlow > 0.001f ||
                 settings.AircraftIRBodyGlow > 0.001f) &&
                maxIntensity > 0.05f)
            {
                AddCandidate(
                    unit,
                    unit.transform,
                    Vector3.up * unit.maxRadius * 0.18f,
                    ThermalUnitClass.Aircraft,
                    ThermalSourceKind.Body,
                    burning,
                    maxIntensity,
                    Mathf.Max(2f, unit.maxRadius * 0.45f));
            }
        }

        private void AddGroundSources(
            Unit unit,
            GroundVehicle ground,
            bool burning,
            ThermalGlowSettings settings)
        {
            float sourceIntensity = AddExistingSources(
                unit,
                ThermalUnitClass.Ground,
                burning,
                settings);
            float maxIntensity = sourceIntensity;
            if (burning)
            {
                maxIntensity = Mathf.Max(
                    maxIntensity,
                    settings.BurningHeat);
            }

            if (sourceIntensity <= 0.05f)
            {
                float topSpeed = 20f;
                try
                {
                    topSpeed = ground.GetTopSpeed();
                }
                catch
                {
                }

                float speed01 = Mathf.Clamp01(
                    Mathf.Abs(unit.speed) /
                    Mathf.Max(1f, topSpeed));
                float heat = Mathf.Lerp(
                    settings.GroundIdleHeat,
                    settings.GroundMovingHeat,
                    speed01);
                heat += UpdateFiringHeat(
                    unit,
                    settings.GroundFiringHeat,
                    settings);
                heat = Mathf.Clamp(heat, 0f, MaxHeat);
                if (burning)
                {
                    heat = Mathf.Max(heat, settings.BurningHeat);
                }

                ThermalAnchor anchor = GetEngineAnchor(unit, false);
                if (anchor != null)
                {
                    AddCandidate(
                        unit,
                        anchor.Transform,
                        anchor.LocalOffset,
                        ThermalUnitClass.Ground,
                        ThermalSourceKind.Engine,
                        burning,
                        heat,
                        Mathf.Max(1.2f, unit.maxRadius * 0.18f));
                }

                maxIntensity = heat;
            }

            if (maxIntensity > 0.05f)
            {
                _unitSignatures[unit.GetInstanceID()] =
                    Mathf.Clamp(maxIntensity, 0f, MaxHeat);
            }

            if (settings.GroundBodyGlow > 0.001f &&
                maxIntensity > 0.05f)
            {
                AddCandidate(
                    unit,
                    unit.transform,
                    Vector3.up * unit.maxRadius * 0.15f,
                    ThermalUnitClass.Ground,
                    ThermalSourceKind.Body,
                    burning,
                    maxIntensity * settings.GroundBodyGlow,
                    Mathf.Max(2f, unit.maxRadius * 0.8f));
            }
        }

        private void AddShipSources(
            Unit unit,
            Ship ship,
            bool burning,
            ThermalGlowSettings settings)
        {
            float throttle = 0f;
            try
            {
                ShipInputs inputs = ship.GetInputs();
                if (inputs != null)
                {
                    throttle = Mathf.Clamp01(inputs.throttle);
                }
            }
            catch
            {
            }

            float speed01 = Mathf.Clamp01(
                Mathf.Abs(unit.speed) / 15f);
            float shipHeat = Mathf.Lerp(
                settings.ShipIdleHeat,
                settings.ShipThrottleHeat,
                Mathf.Max(throttle, speed01));
            if (burning)
            {
                shipHeat = Mathf.Max(shipHeat, settings.BurningHeat);
            }

            // Ships have no cockpit IR gauge and often no IRSource list.
            // Always synthesize a signature from speed/throttle so the
            // hull mask has a stable, movement-driven intensity.
            _unitSignatures[unit.GetInstanceID()] =
                Mathf.Clamp(shipHeat, 0f, MaxHeat);

            float sourceIntensity = AddExistingSources(
                unit,
                ThermalUnitClass.Ship,
                burning,
                settings);
            float maxIntensity = Mathf.Max(
                sourceIntensity,
                shipHeat);
            if (burning)
            {
                maxIntensity = Mathf.Max(
                    maxIntensity,
                    settings.BurningHeat);
            }

            if (sourceIntensity <= 0.05f)
            {
                ThermalAnchor anchor = GetEngineAnchor(unit, true);
                if (anchor != null)
                {
                    AddCandidate(
                        unit,
                        anchor.Transform,
                        anchor.LocalOffset,
                        ThermalUnitClass.Ship,
                        ThermalSourceKind.Engine,
                        burning,
                        shipHeat,
                        Mathf.Max(2f, unit.maxRadius * 0.12f));
                }
            }

            if (settings.ShipBodyGlow > 0.001f &&
                maxIntensity > 0.05f)
            {
                AddCandidate(
                    unit,
                    unit.transform,
                    Vector3.up * unit.maxRadius * 0.2f,
                    ThermalUnitClass.Ship,
                    ThermalSourceKind.Body,
                    burning,
                    maxIntensity * settings.ShipBodyGlow,
                    Mathf.Max(3f, unit.maxRadius * 0.9f));
            }
        }

        private float AddExistingSources(
            Unit unit,
            ThermalUnitClass unitClass,
            bool burning,
            ThermalGlowSettings settings)
        {
            float maxIntensity = 0f;
            List<IRSource> sources = GetIRSources(unit);
            if (sources == null)
            {
                return 0f;
            }

            for (int i = 0; i < sources.Count; i++)
            {
                IRSource source = sources[i];
                if (source == null || source.transform == null)
                {
                    continue;
                }

                if (source.flare)
                {
                    continue;
                }

                if (Vector3.Distance(
                        source.transform.position,
                        unit.transform.position) > 100f)
                {
                    continue;
                }

                float intensity = Mathf.Clamp(
                    source.intensity,
                    0f,
                    MaxHeat);
                if (intensity <= 0.05f)
                {
                    continue;
                }

                maxIntensity = Mathf.Max(maxIntensity, intensity);
                AddCandidate(
                    unit,
                    source.transform,
                    Vector3.zero,
                    unitClass,
                    ThermalSourceKind.Engine,
                    burning,
                    intensity,
                    Mathf.Max(1.2f, unit.maxRadius * 0.12f));
            }

            return maxIntensity;
        }

        private void AddMuzzleSources(
            Unit unit,
            bool aircraft,
            ThermalGlowSettings settings)
        {
            if (settings.MuzzleHeat <= 0.01f ||
                unit.weaponStations == null)
            {
                return;
            }

            for (int i = 0; i < unit.weaponStations.Count; i++)
            {
                WeaponStation station = unit.weaponStations[i];
                if (station == null ||
                    station.LastFiredTime <= 0f)
                {
                    continue;
                }

                float age = Time.time - station.LastFiredTime;
                if (age < 0f || age > 1.5f)
                {
                    continue;
                }

                Transform anchor = unit.transform;
                bool hasTurret = false;
                if (station.Turrets != null &&
                    station.Turrets.Count > 0 &&
                    station.Turrets[0] != null)
                {
                    anchor = station.Turrets[0].transform;
                    hasTurret = true;
                }

                if (aircraft && !hasTurret)
                {
                    continue;
                }

                float intensity = settings.MuzzleHeat *
                    (1f - age / 1.5f);
                if (intensity <= 0.05f)
                {
                    continue;
                }

                AddCandidate(
                    unit,
                    anchor,
                    Vector3.zero,
                    unit is Aircraft
                        ? ThermalUnitClass.Aircraft
                        : (unit is Ship
                            ? ThermalUnitClass.Ship
                            : ThermalUnitClass.Ground),
                    ThermalSourceKind.Muzzle,
                    false,
                    intensity,
                    Mathf.Max(1f, unit.maxRadius * 0.12f));
            }
        }

        private void AddEffectSources(ThermalGlowSettings settings)
        {
            if (settings.IncludeExplosions)
            {
                AddExplosionEffects(settings);
            }
        }

        private void RefreshEffectCaches(
            float now,
            ThermalGlowSettings settings)
        {
            if (now < _nextEffectScan)
            {
                return;
            }

            _nextEffectScan = now + 0.5f;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                int step = _effectScanStep;
                _effectScanStep = (_effectScanStep + 1) % 2;
                if (step == 0 && settings.IncludeExplosions)
                {
                    _shockwaveCache =
                        UnityEngine.Object.FindObjectsByType<Shockwave>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    return;
                }

                if (step == 1 && settings.IncludeExplosions)
                {
                    _explosionAudioCache =
                        UnityEngine.Object.FindObjectsByType<ExplosionAudio>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    return;
                }
            }
        }

        private void AddExplosionEffects(ThermalGlowSettings settings)
        {
            Shockwave[] waves = _shockwaveCache;
            if (waves == null)
            {
                return;
            }

            _activeExplosionIds.Clear();
            _staleExplosionIds.Clear();

            for (int i = 0; i < waves.Length; i++)
            {
                Shockwave wave = waves[i];
                if (wave == null ||
                    !wave.isActiveAndEnabled ||
                    wave.transform == null)
                {
                    continue;
                }

                float yieldKilotons = ReadFloat(
                    ShockwaveYieldField,
                    wave,
                    0.00001f);
                float blastRadius = ReadFloat(
                    ShockwaveBlastRadiusField,
                    wave,
                    0f);
                AddExplosionCandidate(
                    wave.GetInstanceID(),
                    wave.transform,
                    Mathf.Max(0.1f, yieldKilotons * 1000000f),
                    blastRadius,
                    settings);
            }

            ExplosionAudio[] audios = _explosionAudioCache;
            if (audios != null)
            {
                for (int i = 0; i < audios.Length; i++)
                {
                    ExplosionAudio audio = audios[i];
                    if (audio == null ||
                        !audio.isActiveAndEnabled ||
                        audio.transform == null)
                    {
                        continue;
                    }

                    Shockwave parentWave =
                        audio.GetComponentInParent<Shockwave>(true);
                    if (parentWave != null &&
                        parentWave.isActiveAndEnabled)
                    {
                        continue;
                    }

                    AddExplosionCandidate(
                        audio.GetInstanceID(),
                        audio.transform,
                        Mathf.Max(0.1f, ReadExplosionAudioYield(audio)),
                        0f,
                        settings);
                }
            }

            foreach (KeyValuePair<int, ExplosionState> entry in _explosions)
            {
                if (!_activeExplosionIds.Contains(entry.Key))
                {
                    _staleExplosionIds.Add(entry.Key);
                }
            }

            for (int i = 0; i < _staleExplosionIds.Count; i++)
            {
                _explosions.Remove(_staleExplosionIds[i]);
            }
        }

        private void AddExplosionCandidate(
            int id,
            Transform anchor,
            float yieldKg,
            float blastRadius,
            ThermalGlowSettings settings)
        {
            if (anchor == null)
            {
                return;
            }

            if (SuppressedExplosionRoots != null &&
                SuppressedExplosionRoots.Count > 0)
            {
                Transform prefabRoot =
                    ExplosionPrefab.ResolveRoot(anchor);
                if (prefabRoot != null &&
                    SuppressedExplosionRoots.Contains(
                        prefabRoot.GetInstanceID()))
                {
                    return;
                }
            }

            _activeExplosionIds.Add(id);
            ExplosionState state;
            if (!_explosions.TryGetValue(id, out state))
            {
                float yieldScale = Mathf.Clamp01(
                    Mathf.Log10(Mathf.Max(0.1f, yieldKg)) / 5f);
                state = new ExplosionState
                {
                    Anchor = anchor,
                    StartTime = Time.time,
                    Duration = Mathf.Max(
                        0.5f,
                        settings.ExplosionDuration *
                        Mathf.Lerp(0.5f, 2f, yieldScale)),
                    Intensity = Mathf.Lerp(
                        4f,
                        settings.ExplosionHeat,
                        yieldScale),
                    WorldRadius = Mathf.Max(
                        4f,
                        blastRadius > 0.1f
                            ? blastRadius *
                              settings.ExplosionRadiusScale
                            : Mathf.Pow(
                                  Mathf.Max(0.1f, yieldKg),
                                  1f / 3f) * 2.5f),
                    Label = "Explosion"
                };
                _explosions[id] = state;
            }

            float age = Time.time - state.StartTime;
            if (age < 0f || age > state.Duration)
            {
                return;
            }

            float progress = Mathf.Clamp01(
                age / Mathf.Max(0.01f, state.Duration));
            float intensity = state.Intensity *
                Mathf.Pow(1f - progress, 1.15f);
            if (intensity <= 0.05f)
            {
                return;
            }

            _effectUnits.Add(id);
            AddCandidate(
                null,
                anchor,
                Vector3.zero,
                ThermalUnitClass.Effect,
                ThermalSourceKind.Explosion,
                false,
                intensity,
                state.WorldRadius *
                Mathf.Lerp(1f, 1.35f, progress),
                state.Label);
        }

        private static float ReadExplosionAudioYield(ExplosionAudio audio)
        {
            if (ExplosionSoundsField == null ||
                ExplosionSoundYieldField == null ||
                audio == null)
            {
                return 10f;
            }

            try
            {
                Array sounds = ExplosionSoundsField.GetValue(audio) as Array;
                if (sounds == null)
                {
                    return 10f;
                }

                float yield = 0f;
                for (int i = 0; i < sounds.Length; i++)
                {
                    object sound = sounds.GetValue(i);
                    yield = Mathf.Max(
                        yield,
                        ReadFloat(
                            ExplosionSoundYieldField,
                            sound,
                            0f));
                }

                return yield > 0.1f ? yield : 10f;
            }
            catch
            {
                return 10f;
            }
        }

        private Candidate AddCandidate(
            Unit unit,
            Transform anchor,
            Vector3 localOffset,
            ThermalUnitClass unitClass,
            ThermalSourceKind kind,
            bool burning,
            float intensity,
            float worldRadius,
            string label = null)
        {
            List<Candidate> target = _candidateWriteTarget ?? _candidates;
            if (anchor == null ||
                intensity <= 0.05f ||
                target.Count >= MaxCandidates)
            {
                return null;
            }

            Candidate candidate;
            if (_rebuildInProgress)
            {
                candidate = new Candidate();
            }
            else if (_candidateCursor < _candidatePool.Count)
            {
                candidate = _candidatePool[_candidateCursor];
            }
            else
            {
                candidate = new Candidate();
                _candidatePool.Add(candidate);
            }

            if (!_rebuildInProgress)
            {
                _candidateCursor++;
            }
            candidate.Reset();
            candidate.Unit = unit;
            candidate.Label = label ?? string.Empty;
            candidate.Anchor = anchor;
            candidate.LocalOffset = localOffset;
            candidate.Class = unitClass;
            candidate.Kind = kind;
            candidate.Burning = burning;
            candidate.Intensity = Mathf.Clamp(intensity, 0f, MaxHeat);
            candidate.WorldRadius = Mathf.Max(0.1f, worldRadius);
            target.Add(candidate);
            return candidate;
        }

        private void UpdateVisibleCandidates(
            Camera camera,
            ThermalGlowSettings settings)
        {
            _visibleCandidates.Clear();
            _reportCandidates.Clear();
            int occludedCount = 0;
            float halfFovTan = Mathf.Tan(
                camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float minRadius = 0.0025f;
            int maxSources = Mathf.Clamp(
                settings.MaxSources,
                1,
                MaxShaderSources);

            for (int i = 0; i < _candidates.Count; i++)
            {
                Candidate candidate = _candidates[i];
                if (candidate.Anchor == null ||
                    (candidate.Unit != null &&
                     candidate.Unit.disabled &&
                     !candidate.Burning))
                {
                    continue;
                }

                candidate.Position = candidate.Anchor.TransformPoint(
                    candidate.LocalOffset);
                candidate.Viewport = camera.WorldToViewportPoint(
                    candidate.Position);
                if (candidate.Viewport.z <= 0f ||
                    candidate.Viewport.x < -0.15f ||
                    candidate.Viewport.x > 1.15f ||
                    candidate.Viewport.y < -0.15f ||
                    candidate.Viewport.y > 1.15f)
                {
                    continue;
                }

                candidate.Distance = Vector3.Distance(
                    camera.transform.position,
                    candidate.Position);
                if (candidate.Distance > settings.MaxRange)
                {
                    continue;
                }

                float radius = candidate.WorldRadius /
                    Mathf.Max(
                        0.001f,
                        candidate.Distance *
                        Mathf.Max(0.05f, halfFovTan));
                float scaledRadius = radius *
                    Mathf.Max(0.05f, settings.RadiusScale);
                float maxRadius = candidate.Kind ==
                    ThermalSourceKind.Explosion
                    ? 0.20f
                    : candidate.Kind ==
                        ThermalSourceKind.Body
                        ? 0.14f
                        : candidate.Kind ==
                            ThermalSourceKind.Muzzle
                            ? 0.05f
                            : 0.07f;
                candidate.Clamped = scaledRadius > maxRadius;
                candidate.ScreenRadius = Mathf.Clamp(
                    scaledRadius,
                    minRadius,
                    maxRadius);

                float classStrength = candidate.Class ==
                    ThermalUnitClass.Ground
                    ? settings.GroundStrength
                    : (candidate.Class == ThermalUnitClass.Ship
                        ? settings.ShipStrength
                        : 1f);
                float intensity = Mathf.Clamp01(
                    candidate.Intensity / MaxHeat) *
                    Mathf.Max(0f, classStrength);
                float fadeStart = settings.MaxRange * 0.8f;
                float fadeT = Mathf.InverseLerp(
                    fadeStart,
                    settings.MaxRange,
                    candidate.Distance);
                intensity *= 1f - Mathf.SmoothStep(0f, 1f, fadeT);
                if (intensity <= 0.001f)
                {
                    continue;
                }

                candidate.Priority = intensity *
                    (0.25f + 0.75f * Mathf.Clamp01(
                        candidate.ScreenRadius * 6f));
                if (candidate.Kind == ThermalSourceKind.Explosion)
                {
                    candidate.Priority += 1.5f;
                }

                candidate.Selected = false;
                candidate.Occluded = settings.RequireLineOfSight &&
                    !HasLineOfSight(camera, candidate);
                _reportCandidates.Add(candidate);
                if (candidate.Occluded)
                {
                    occludedCount++;
                    continue;
                }

                _visibleCandidates.Add(candidate);
            }

            _visibleCandidates.Sort(CompareCandidates);
            _reportCandidates.Sort(CompareCandidates);

            for (int i = 0; i < _sourceData.Length; i++)
            {
                _sourceData[i] = Vector4.zero;
                _sourceMetaData[i] = Vector4.zero;
            }

            // Engine candidates and the aircraft body candidate only keep
            // the body mask's visible-unit list populated. They must not
            // consume shader source slots: aircraft body heat is drawn from
            // the mesh mask, not from a screen-space dot.
            int shaderCount = 0;
            int maskOnlyCount = 0;
            for (int i = 0; i < _visibleCandidates.Count; i++)
            {
                Candidate candidate = _visibleCandidates[i];
                bool maskOnly =
                    candidate.Kind == ThermalSourceKind.Engine ||
                    (candidate.Class == ThermalUnitClass.Aircraft &&
                     candidate.Kind == ThermalSourceKind.Body);
                if (maskOnly)
                {
                    candidate.Selected = false;
                    maskOnlyCount++;
                    continue;
                }

                if (shaderCount >= maxSources)
                {
                    candidate.Selected = false;
                    continue;
                }

                candidate.Selected = true;
                float classStrength = candidate.Class ==
                    ThermalUnitClass.Ground
                    ? settings.GroundStrength
                    : (candidate.Class == ThermalUnitClass.Ship
                        ? settings.ShipStrength
                        : 1f);
                _sourceData[shaderCount] = new Vector4(
                    candidate.Viewport.x,
                    candidate.Viewport.y,
                    candidate.ScreenRadius,
                    Mathf.Clamp01(candidate.Intensity / MaxHeat) *
                    Mathf.Max(0f, classStrength));
                float kindCode = 0f;
                if (candidate.Kind == ThermalSourceKind.Body)
                {
                    kindCode = 1f;
                }
                else if (candidate.Kind == ThermalSourceKind.Explosion)
                {
                    kindCode = 3f;
                }
                else if (candidate.Kind == ThermalSourceKind.Muzzle)
                {
                    kindCode = 4f;
                }

                _sourceMetaData[shaderCount] = new Vector4(
                    candidate.Unit == null ? 1f : 0f,
                    kindCode,
                    candidate.Viewport.z,
                    0f);
                shaderCount++;
            }

            Snapshot.ShownCount = shaderCount;
            Snapshot.MaskOnlySources = maskOnlyCount;

            int reportCount = Mathf.Min(
                _reportCandidates.Count,
                ThermalGlowSnapshot.MaxReportSources);
            for (int i = 0; i < reportCount; i++)
            {
                Candidate candidate = _reportCandidates[i];
                ThermalSourceSnapshot source = Snapshot.Sources[i];
                source.Reset();
                if (candidate.Unit != null)
                {
                    source.UnitName = string.IsNullOrEmpty(
                        candidate.Unit.unitName)
                        ? candidate.Unit.name
                        : candidate.Unit.unitName;
                }
                else
                {
                    source.UnitName = string.IsNullOrEmpty(candidate.Label)
                        ? "Effect"
                        : candidate.Label;
                }

                source.UnitClass = UnitClassNames[(int)candidate.Class];
                source.Kind = SourceKindNames[(int)candidate.Kind];
                source.Intensity = candidate.Intensity;
                source.Distance = candidate.Distance;
                source.ScreenX = candidate.Viewport.x;
                source.ScreenY = candidate.Viewport.y;
                source.ScreenRadius = candidate.ScreenRadius;
                source.Occluded = candidate.Occluded;
                source.Selected = candidate.Selected;
            }

            Snapshot.CandidateCount = _candidates.Count;
            Snapshot.SourceCount = reportCount;
            Snapshot.VisibleCount = _visibleCandidates.Count;
            Snapshot.OccludedCount = occludedCount;
            Snapshot.AircraftUnits = _aircraftUnits.Count;
            Snapshot.GroundUnits = _groundUnits.Count;
            Snapshot.ShipUnits = _shipUnits.Count;
            Snapshot.EffectUnits = _effectUnits.Count;
            Snapshot.AircraftSources = 0;
            Snapshot.GroundSources = 0;
            Snapshot.ShipSources = 0;
            Snapshot.EffectSources = 0;
            for (int i = 0; i < _candidates.Count; i++)
            {
                switch (_candidates[i].Class)
                {
                    case ThermalUnitClass.Aircraft:
                        Snapshot.AircraftSources++;
                        break;
                    case ThermalUnitClass.Ground:
                        Snapshot.GroundSources++;
                        break;
                    case ThermalUnitClass.Ship:
                        Snapshot.ShipSources++;
                        break;
                    default:
                        Snapshot.EffectSources++;
                        break;
                }
            }

            Snapshot.EngineSources = 0;
            Snapshot.BodySources = 0;
            Snapshot.MuzzleSources = 0;
            Snapshot.ExplosionSources = 0;
            Snapshot.ClampedSources = 0;
            Snapshot.MaxSourceScreenRadius = 0f;
            for (int i = 0; i < _visibleCandidates.Count; i++)
            {
                Candidate candidate = _visibleCandidates[i];
                switch (candidate.Kind)
                {
                    case ThermalSourceKind.Engine:
                        Snapshot.EngineSources++;
                        break;
                    case ThermalSourceKind.Body:
                        Snapshot.BodySources++;
                        break;
                    case ThermalSourceKind.Muzzle:
                        Snapshot.MuzzleSources++;
                        break;
                    case ThermalSourceKind.Explosion:
                        Snapshot.ExplosionSources++;
                        break;
                }

                Snapshot.MaxSourceScreenRadius = Mathf.Max(
                    Snapshot.MaxSourceScreenRadius,
                    candidate.ScreenRadius);
                if (candidate.Clamped)
                {
                    Snapshot.ClampedSources++;
                }
            }
        }

        private void ApplyGlobals()
        {
            // The feed shader now consumes only the tracked source arrays
            // (for heat/effect heat). Legacy ThermalColor/Contour globals
            // were never read by PilotVisionFeed and are not uploaded.
            Shader.SetGlobalFloat(
                PilotVisionGlobals.ThermalCount,
                Snapshot.ShownCount);
            Shader.SetGlobalVectorArray(
                PilotVisionGlobals.ThermalSources,
                _sourceData);
            Shader.SetGlobalVectorArray(
                PilotVisionGlobals.ThermalSourceMeta,
                _sourceMetaData);
        }

        private float UpdateFiringHeat(
            Unit unit,
            float targetHeat,
            ThermalGlowSettings settings)
        {
            if (unit == null)
            {
                return 0f;
            }

            int key = unit.GetInstanceID();
            FiringHeatState state;
            if (!_firingHeat.TryGetValue(key, out state))
            {
                state = new FiringHeatState
                {
                    LastTime = Time.time
                };
                _firingHeat[key] = state;
            }

            float now = Time.time;
            float deltaTime = Mathf.Clamp(
                now - state.LastTime,
                0f,
                0.5f);
            state.LastTime = now;

            float target = HasRecentFiring(unit, 0.75f)
                ? Mathf.Max(0f, targetHeat)
                : 0f;
            float rate = target > state.Heat
                ? settings.FiringHeatBuildRate
                : settings.FiringHeatCoolRate;
            state.Heat = Mathf.MoveTowards(
                state.Heat,
                target,
                Mathf.Max(0f, rate) * deltaTime);
            return state.Heat;
        }

        private static bool HasRecentFiring(Unit unit, float window)
        {
            if (unit == null ||
                unit.weaponStations == null)
            {
                return false;
            }

            for (int i = 0; i < unit.weaponStations.Count; i++)
            {
                WeaponStation station = unit.weaponStations[i];
                if (station == null || station.LastFiredTime <= 0f)
                {
                    continue;
                }

                float age = Time.time - station.LastFiredTime;
                if (age >= 0f && age <= window)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasLineOfSight(Camera camera, Candidate candidate)
        {
            int key = candidate.Anchor.GetInstanceID() * 8 +
                      (int)candidate.Kind;
            LineOfSightCache cached;
            if (_lineOfSight.TryGetValue(key, out cached) &&
                Time.unscaledTime < cached.NextCheck)
            {
                return cached.Visible;
            }

            if (_losBudget <= 0)
            {
                return true;
            }

            _losBudget--;
            _losQueries++;

            Vector3 start = camera.transform.position +
                camera.transform.forward *
                (camera.nearClipPlane + 0.25f);
            Vector3 end = candidate.Position;
            float distance = Vector3.Distance(start, end);
            bool visible = true;
            if (distance > camera.nearClipPlane + 0.3f)
            {
                int mask = ~((1 << OwnAircraftIsolation.PanelLayer) |
                             (1 << OwnAircraftIsolation.CockpitExternalLayer) |
                             (1 << OwnAircraftIsolation.FeedLayer) |
                             (1 << OwnAircraftIsolation.WorldOnlyLayer) |
                             (1 << 5));
                int hitCount = Physics.RaycastNonAlloc(
                    start,
                    (end - start) / Mathf.Max(distance, 0.0001f),
                    _losHits,
                    distance,
                    mask,
                    QueryTriggerInteraction.Ignore);
                float nearest = float.MaxValue;
                Unit nearestUnit = null;
                for (int i = 0; i < hitCount; i++)
                {
                    RaycastHit hit = _losHits[i];
                    Unit hitUnit = hit.collider != null
                        ? hit.collider.GetComponentInParent<Unit>()
                        : null;
                    if (hitUnit != null &&
                        hitUnit == _localAircraft)
                    {
                        // The player's own airframe must never occlude a
                        // target for the cockpit/pod sensor.
                        continue;
                    }

                    if (hit.distance < nearest)
                    {
                        nearest = hit.distance;
                        nearestUnit = hitUnit;
                    }
                }

                visible =
                    nearestUnit == null ||
                    (candidate.Unit != null &&
                     nearestUnit == candidate.Unit) ||
                    nearest >= distance - 1.5f;
            }

            if (cached == null)
            {
                cached = new LineOfSightCache();
                _lineOfSight[key] = cached;
            }

            cached.Visible = visible;
            cached.NextCheck = Time.unscaledTime + 0.6f;
            return visible;
        }

        private ThermalAnchor GetEngineAnchor(Unit unit, bool ship)
        {
            int key = unit.GetInstanceID();
            ThermalAnchor cached;
            if (_engineAnchors.TryGetValue(key, out cached) &&
                cached != null &&
                cached.Transform != null)
            {
                return cached;
            }

            Transform anchor = null;
            string[] terms = ship
                ? new[]
                {
                    "engine", "funnel", "stack", "propeller",
                    "exhaust", "smokestack"
                }
                : new[]
                {
                    "engine", "exhaust", "muffler",
                    "motor", "turbine"
                };
            Transform[] transforms =
                unit.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length && anchor == null; i++)
            {
                Transform transform = transforms[i];
                if (transform == null)
                {
                    continue;
                }

                string name = transform.name;
                for (int j = 0; j < terms.Length; j++)
                {
                    if (name.IndexOf(
                            terms[j],
                            StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        anchor = transform;
                        break;
                    }
                }
            }

            ThermalAnchor result = new ThermalAnchor();
            if (anchor != null)
            {
                result.Transform = anchor;
                result.LocalOffset = Vector3.zero;
            }
            else
            {
                result.Transform = unit.transform;
                result.LocalOffset = new Vector3(
                    0f,
                    unit.maxRadius * (ship ? 0.2f : 0.15f),
                    -unit.maxRadius * (ship ? 0.45f : 0.35f));
            }

            _engineAnchors[key] = result;
            return result;
        }

        private static float ReadFloat(
            FieldInfo field,
            object target,
            float fallback)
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

        private List<IRSource> GetIRSources(Unit unit)
        {
            if (unit == null)
            {
                return null;
            }

            int key = unit.GetInstanceID();
            List<IRSource> sources;
            if (_irSources.TryGetValue(key, out sources))
            {
                return sources;
            }

            if (UnitIRSourcesField != null)
            {
                try
                {
                    sources =
                        UnitIRSourcesField.GetValue(unit) as List<IRSource>;
                }
                catch
                {
                    sources = null;
                }
            }

            _irSources[key] = sources;
            return sources;
        }

        private bool IsBurning(Unit unit)
        {
            if (FuelTankOnFireField == null || unit == null)
            {
                return false;
            }

            int key = unit.GetInstanceID();
            FuelTank[] tanks;
            if (!_fuelTanks.TryGetValue(key, out tanks))
            {
                tanks = unit.GetComponentsInChildren<FuelTank>(true);
                _fuelTanks[key] = tanks;
            }

            if (tanks == null)
            {
                return false;
            }

            for (int i = 0; i < tanks.Length; i++)
            {
                FuelTank tank = tanks[i];
                if (tank == null)
                {
                    continue;
                }

                try
                {
                    object value = FuelTankOnFireField.GetValue(tank);
                    if (value is bool && (bool)value)
                    {
                        return true;
                    }
                }
                catch
                {
                }
            }

            return false;
        }

        private static int CompareCandidates(Candidate a, Candidate b)
        {
            return b.Priority.CompareTo(a.Priority);
        }
    }
}
