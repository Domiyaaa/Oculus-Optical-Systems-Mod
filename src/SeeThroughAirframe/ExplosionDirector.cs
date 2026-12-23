using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal struct ExplosionEvent
    {
        public float Time;
        public float YieldKg;
        public Vector3 Position;
        public Vector3 Normal;
        public ExplosionSurface Surface;
        public string Source;
        public Transform Root;
    }

    internal struct ExplosionBlastVolume
    {
        public Vector3 Center;
        public float Radius;
    }

    internal sealed class ExplosionInstance
    {
        public int Id;
        public Transform Root;
        public Vector3 Position;
        public Vector3 Normal;
        public float YieldKg;
        public float BlastYieldKg;
        public ExplosionRole Role;
        public ExplosionSurface Surface;
        public ExplosionProfile Profile;
        public float StartTime;
        public float Seed;
        public string Source;

        public float Age;
        public float Flash;
        public float Fireball;
        public float Smoke;
        public float Dust;
        public float Debris;
        public float Shock;
        public float ShockProgress;
        public float FireballRadius;
        public float SmokeRadius;
        public float DustRadius;
        public float ShockRadius;
        public float SmokeRise;
        public float ExposureEv;
        public float FlashIntensity;
        public Vector3 SmokeDrift;
        public Vector3 DustDrift;
        public Shockwave Wave;
        public bool ShockwaveLinked;
        public float ShockwavePropagation;
        public float ShockwaveRadius;
        public readonly HashSet<int> RootIds =
            new HashSet<int>();
        public int MergedEvents;
        private float _lastUpdate;

        // Anchor provenance. The mask is built from Position, so the
        // anchor must only ever move for a deliberate, logged reason.
        public Vector3 AnchorPosition;
        public string AnchorSource = "unknown";
        public int AnchorRank;
        public bool UnitBound;
        public int AnchorMutations;
        public string AnchorLastCause = "register";
        public float AnchorLockTime;

        // Motion probe. World-space deltas make a camera- or unit-bound
        // anchor distinguishable from ordinary parallax.
        public Vector3 ProbePosition;
        public Vector3 ProbeCamera;
        public float ProbeTime;
        public Vector3 DeltaWorld;
        public Vector3 DeltaCamera;
        public float Coupling;
        public float MaxDrift;
        public float RangeToCamera;
        public float RangeMin;
        public float RangeMax;
        public float SmokeDriftMagnitude;
        public float DustDriftMagnitude;

        // Representative puff offset, tracked to prove the cloud offsets
        // are world-space rather than camera-space.
        public float SmokeOffsetTime;
        public Vector3 SmokeOffsetWorld;
        public Vector3 SmokeOffsetDelta;

        // Per-group mask budget, rebuilt every frame by the renderer.
        public int CloudQuads;
        public Vector3 CloudMin;
        public Vector3 CloudMax;
        public bool HasCloudBounds;
        public float CloudExtent;
        public float MaxMergeDistance;

        // Prefab-native source of truth.
        public Transform PrefabRoot;
        public string PrefabName = "none";
        public bool PrefabBound;
        public float PrefabLifetime;
        public Light PrefabLight;
        public readonly List<PrefabParticleSource> PrefabSources =
            new List<PrefabParticleSource>(32);

        public bool Alive
        {
            get
            {
                float lifetime = Profile.MaxLifetime;
                if (PrefabBound && PrefabLifetime > lifetime)
                {
                    lifetime = PrefabLifetime;
                }

                return Age <= lifetime;
            }
        }

        public void Update(
            float now,
            Vector3 wind,
            float driftLimit)
        {
            float deltaTime = _lastUpdate <= 0f
                ? 0f
                : Mathf.Max(0f, now - _lastUpdate);
            _lastUpdate = now;
            if (deltaTime > 0f)
            {
                SmokeDrift += wind * (deltaTime * 0.35f);
                DustDrift += wind * (deltaTime * 0.55f);
            }

            // Wind may lean the cloud, but it must not walk it away from
            // the blast over a 30 s heavy cookoff.
            float smokeLimit = Mathf.Max(
                0.25f,
                Profile.SmokeRadius * driftLimit);
            if (SmokeDrift.sqrMagnitude > smokeLimit * smokeLimit)
            {
                SmokeDrift = SmokeDrift.normalized * smokeLimit;
            }

            float dustLimit = Mathf.Max(
                0.25f,
                Profile.DustRadius * driftLimit);
            if (DustDrift.sqrMagnitude > dustLimit * dustLimit)
            {
                DustDrift = DustDrift.normalized * dustLimit;
            }

            SmokeDriftMagnitude = SmokeDrift.magnitude;
            DustDriftMagnitude = DustDrift.magnitude;

            Age = Mathf.Max(0f, now - StartTime);

            float flashT = Mathf.Clamp01(
                Age / Mathf.Max(0.01f, Profile.FlashDuration));
            Flash = 1f - flashT;
            Flash *= Flash;
            FlashIntensity = Profile.FlashIntensity * Flash;

            float fireT = Mathf.Clamp01(
                Age / Mathf.Max(0.05f, Profile.FireballDuration));
            float ignition = Mathf.Clamp01(Age / 0.06f);
            Fireball = ignition *
                Mathf.Pow(1f - fireT, 0.68f);

            float smokeIn = Mathf.Clamp01(Age / 0.30f);
            float smokeNorm = Mathf.Clamp01(
                Age / Mathf.Max(0.1f, Profile.SmokeDuration));
            Smoke = smokeIn *
                Mathf.Pow(1f - smokeNorm, 0.85f) *
                Profile.SmokeOpacityScale;

            float dustIn = Mathf.Clamp01(Age / 0.20f);
            float dustNorm = Mathf.Clamp01(
                Age / Mathf.Max(0.1f, Profile.DustDuration));
            Dust = dustIn *
                Mathf.Pow(1f - dustNorm, 0.90f) *
                Profile.DustOpacityScale;

            ShockProgress = Mathf.Clamp01(
                Age / Mathf.Max(0.01f, Profile.ShockDuration));
            Shock = Mathf.Pow(1f - ShockProgress, 1.4f);

            float debrisIn = Mathf.Clamp01(Age / 0.08f);
            float debrisOut = Mathf.Clamp01(
                (Age - Profile.DebrisDuration * 0.40f) /
                Mathf.Max(0.1f, Profile.DebrisDuration * 0.60f));
            Debris = debrisIn * (1f - debrisOut);

            FireballRadius = Profile.FireballRadius *
                (0.25f + 0.75f * (1f - Mathf.Exp(-Age / 0.18f)));
            SmokeRadius = Profile.SmokeRadius *
                (0.20f + 0.80f * (1f - Mathf.Exp(-Age / 0.85f)));
            DustRadius = Profile.DustRadius *
                (0.15f + 0.85f * (1f - Mathf.Exp(-Age / 0.55f)));
            ShockRadius = Profile.ShockRadius *
                (0.10f + 0.90f * ShockProgress);
            SmokeRise = Profile.SmokeRise *
                Mathf.Clamp01(Age / Mathf.Max(1f, Profile.SmokeDuration));

            ShockwaveLinked = false;
            Shock = 0f;
            ShockRadius = 0f;
            if (Wave != null)
            {
                float propagation =
                    ExplosionDirector.ReadShockwavePropagation(Wave);
                float radius =
                    ExplosionDirector.ReadShockwaveRadius(Wave);
                if (radius > 0.1f &&
                    propagation > 0.01f &&
                    propagation <= radius * 1.25f)
                {
                    ShockwavePropagation = propagation;
                    ShockwaveRadius = radius;
                    ShockProgress = Mathf.Clamp01(
                        propagation / radius);
                    Shock = Mathf.Pow(1f - ShockProgress, 1.25f);
                    ShockRadius = propagation;
                    ShockwaveLinked = true;
                }
            }

            // Global flash stop-down removed. Keep the field at zero so the
            // report cannot imply a screen-wide exposure effect.
            ExposureEv = 0f;
        }

        public float Random01(int channel)
        {
            float value = Mathf.Sin(
                (Seed * 91.7f + channel * 37.13f) * 12.9898f) *
                43758.5453f;
            return value - Mathf.Floor(value);
        }

        // Deterministic world-space direction for a puff. Never derived
        // from the camera: a cloud must not swing around its anchor when
        // the aircraft rolls.
        public Vector3 CloudOffset(int index)
        {
            float azimuth = Random01(300 + index) *
                            Mathf.PI * 2f;
            float elevation = (Random01(400 + index) - 0.5f) *
                              1.1f;
            float horizontal = Mathf.Cos(elevation);
            return new Vector3(
                Mathf.Cos(azimuth) * horizontal,
                Mathf.Sin(elevation),
                Mathf.Sin(azimuth) * horizontal);
        }
    }

    internal sealed class ExplosionDirector
    {
        private static readonly FieldInfo ShockwaveYieldField =
            typeof(Shockwave).GetField(
                "yieldKilotons",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo ShockwavePropagationField =
            typeof(Shockwave).GetField(
                "blastPropagation",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo ShockwaveRadiusField =
            typeof(Shockwave).GetField(
                "blastRadius",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo ExplosionSoundsField =
            typeof(ExplosionAudio).GetField(
                "explosionSounds",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo ExplosionSoundYieldField =
            typeof(ExplosionAudio.ExplosionSound).GetField(
                "yield",
                BindingFlags.Instance | BindingFlags.Public);

        private static readonly Regex YieldPattern = new Regex(
            @"(\d+(?:\.\d+)?)\s*(kt|kg|t)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly List<ExplosionInstance> _active =
            new List<ExplosionInstance>(16);
        private readonly Action<string> _log;
        private readonly Dictionary<int, float> _seenRoots =
            new Dictionary<int, float>();
        private readonly List<int> _staleRoots = new List<int>(16);
        private readonly StringBuilder _activeNames = new StringBuilder();
        private readonly StringBuilder _lastDetails = new StringBuilder();

        private int _nextId = 1;
        private float _nextFallbackScan;
        private float _nextParticleScan;
        private float _flash;
        private float _exposureEv;
        private float _lastUpdateTime;
        private float _smoke;
        private float _dust;
        private float _shock;
        private float _core;
        private float _lastScanMs;
        private int _totalRegistered;
        private int _scanRegistered;
        private int _unknownRegistered;
        private int _mergedCount;
        private int _childMerged;
        private int _childRejected;
        private int _capped;
        private int _liveParticleRenderers;
        private int _liveParticles;
        private string _lastSource = "none";
        private string _lastRootName = "none";
        private string _lastReject = "none";
        private float _lastYieldKg;
        private float _lastBlastYieldKg;
        private ExplosionRole _lastRole;
        private ExplosionSurface _lastSurface;
        private ExplosionClass _lastClass;
        private float _lastAge;
        private Vector3 _lastPosition;
        private bool _usingHarmony;
        private ExplosionInstance _strongest;

        // Merge gate diagnostics.
        private int _mergeBlockedSameRoot;
        private int _mergeBlockedDistance;
        private int _mergeBlockedTime;
        private int _mergeAcceptedSameRoot;

        // Anchor mutation log, newest entry last.
        private const int AnchorLogCapacity = 8;
        private readonly AnchorMutation[] _anchorLog =
            new AnchorMutation[AnchorLogCapacity];
        private readonly StringBuilder _anchorLogText =
            new StringBuilder(256);
        private int _anchorLogCount;
        private int _anchorLogNext;

        private const int EventCapacity = 200;
        private readonly List<string> _events =
            new List<string>(EventCapacity);
        private int _mergeBlockLogCount;

        private struct AnchorMutation
        {
            public float Time;
            public string Cause;
            public string Root;
            public Vector3 From;
            public Vector3 To;
            public float Delta;
        }

        private enum MergeKind
        {
            Blast,
            Child
        }

        public ExplosionDirector(Action<string> log = null)
        {
            _log = log;
            _usingHarmony = ExplosionEventHooks.Installed;
        }

        public IReadOnlyList<ExplosionInstance> Active
        {
            get { return _active; }
        }

        public int ActiveCount
        {
            get { return _active.Count; }
        }

        public int TotalRegistered
        {
            get { return _totalRegistered; }
        }

        public int ScanRegistered
        {
            get { return _scanRegistered; }
        }

        public int CappedCount
        {
            get { return _capped; }
        }

        public float LastScanMs
        {
            get { return _lastScanMs; }
        }

        public float Flash
        {
            get { return _flash; }
        }

        public float ExposureEv
        {
            get { return _exposureEv; }
        }

        public float Smoke
        {
            get { return _smoke; }
        }

        public float Dust
        {
            get { return _dust; }
        }

        public float Shock
        {
            get { return _shock; }
        }

        public float Core
        {
            get { return _core; }
        }

        public bool UsingHarmony
        {
            get { return _usingHarmony; }
        }

        public int LiveParticleRenderers
        {
            get { return _liveParticleRenderers; }
        }

        public int LiveParticles
        {
            get { return _liveParticles; }
        }

        public ExplosionInstance Strongest
        {
            get { return _strongest; }
        }

        public int MergeBlockedSameRoot
        {
            get { return _mergeBlockedSameRoot; }
        }

        public int MergeBlockedDistance
        {
            get { return _mergeBlockedDistance; }
        }

        public void CopyPrefabRendererIds(HashSet<int> target)
        {
            if (target == null)
            {
                return;
            }

            target.Clear();
            for (int i = 0; i < _active.Count; i++)
            {
                ExplosionInstance instance = _active[i];
                for (int s = 0; s < instance.PrefabSources.Count; s++)
                {
                    PrefabParticleSource source =
                        instance.PrefabSources[s];
                    if (source != null && source.Renderer != null)
                    {
                        target.Add(
                            source.Renderer.GetInstanceID());
                    }
                }
            }
        }

        public int MaxActive = 10;
        public int MaxStrategic = 2;
        public bool UnknownScan = true;
        public float UnknownYieldKg = 100f;
        public Vector3 WindVelocity;
        public bool DebugLog;
        public bool StrictMerge = true;
        public bool MotionProbe = true;
        public float ProbeInterval = 0.2f;
        public float SmokeDriftLimit = 0.35f;

        public void SetLiveCounts(int renderers, int particles)
        {
            _liveParticleRenderers = renderers;
            _liveParticles = particles;
        }

        public void Reset()
        {
            _active.Clear();
            _seenRoots.Clear();
            _staleRoots.Clear();
            _lastUpdateTime = 0f;
            _nextFallbackScan = 0f;
            _nextParticleScan = 0f;
            _flash = 0f;
            _exposureEv = 0f;
            _smoke = 0f;
            _dust = 0f;
            _shock = 0f;
            _core = 0f;
            _strongest = null;
            _lastAge = 0f;
            _lastSource = "none";
            _lastRootName = "none";
            _lastReject = "reset";
            _lastYieldKg = 0f;
            _lastBlastYieldKg = 0f;
            _lastRole = ExplosionRole.Standard;
            _lastPosition = Vector3.zero;
            _lastClass = ExplosionClass.Micro;
            _lastSurface = ExplosionSurface.Terrain;
            _totalRegistered = 0;
            _scanRegistered = 0;
            _unknownRegistered = 0;
            _mergedCount = 0;
            _childMerged = 0;
            _childRejected = 0;
            _capped = 0;
            _liveParticleRenderers = 0;
            _liveParticles = 0;
            _activeNames.Length = 0;
            _lastDetails.Length = 0;
            _mergeBlockedSameRoot = 0;
            _mergeBlockedDistance = 0;
            _mergeBlockedTime = 0;
            _mergeAcceptedSameRoot = 0;
            _anchorLogCount = 0;
            _anchorLogNext = 0;
            _anchorLogText.Length = 0;
            _mergeBlockLogCount = 0;
            LogEvent("--- reset ---");
            ExplosionEventHooks.Pending.Clear();
        }

        public void CopyBlastVolumes(
            List<ExplosionBlastVolume> target)
        {
            if (target == null)
            {
                return;
            }

            target.Clear();
            for (int i = 0; i < _active.Count; i++)
            {
                ExplosionInstance instance = _active[i];
                if (instance.Profile == null)
                {
                    continue;
                }

                float radius = Mathf.Max(
                    80f,
                    Mathf.Max(
                        instance.Profile.FireballRadius * 2f,
                        instance.Profile.SmokeRadius * 1.5f));
                target.Add(new ExplosionBlastVolume
                {
                    Center = instance.Position,
                    Radius = radius
                });
            }
        }

        public void CopyActiveRootIds(HashSet<int> target)
        {
            if (target == null)
            {
                return;
            }

            target.Clear();
            for (int i = 0; i < _active.Count; i++)
            {
                ExplosionInstance instance = _active[i];
                foreach (int id in instance.RootIds)
                {
                    target.Add(id);
                }
            }
        }

        public void Update(Camera camera, float now)
        {
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            DrainEvents(now);

            if (now >= _nextFallbackScan)
            {
                _nextFallbackScan = now + 0.5f;
                ScanScene(now);
            }

            if (now >= _nextParticleScan)
            {
                _nextParticleScan = now + 1.5f;
                ScanExplosionParticles(now);
            }

            _flash = 0f;
            _smoke = 0f;
            _dust = 0f;
            _shock = 0f;
            _core = 0f;
            _strongest = null;
            float targetExposure = 0f;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ExplosionInstance instance = _active[i];
                instance.Update(now, WindVelocity, SmokeDriftLimit);
                if (!instance.Alive)
                {
                    _active.RemoveAt(i);
                    continue;
                }

                _flash = Mathf.Max(_flash, instance.Flash);
                targetExposure = Mathf.Max(
                    targetExposure,
                    instance.ExposureEv);
                _smoke = Mathf.Max(_smoke, instance.Smoke);
                _dust = Mathf.Max(_dust, instance.Dust);
                _shock = Mathf.Max(_shock, instance.Shock);
                _core = Mathf.Max(_core, instance.Fireball);
                if (_strongest == null ||
                    IsStrongerGroup(instance, _strongest))
                {
                    _strongest = instance;
                }
            }

            float deltaTime = _lastUpdateTime <= 0f
                ? 0f
                : Mathf.Max(0f, now - _lastUpdateTime);
            _lastUpdateTime = now;
            if (targetExposure > _exposureEv)
            {
                float attack = 1f - Mathf.Exp(
                    -deltaTime / 0.075f);
                _exposureEv = Mathf.Lerp(
                    _exposureEv,
                    targetExposure,
                    Mathf.Max(0.35f, attack));
            }
            else
            {
                _exposureEv = Mathf.MoveTowards(
                    _exposureEv,
                    targetExposure,
                    deltaTime * 2.2f);
            }

            if (_strongest != null)
            {
                _lastAge = _strongest.Age;
            }

            if (MotionProbe && camera != null)
            {
                UpdateMotionProbe(camera, now);
            }

            PruneSeenRoots(now);
            _lastScanMs = (float)(
                (System.Diagnostics.Stopwatch.GetTimestamp() - start) *
                1000.0 /
                System.Diagnostics.Stopwatch.Frequency);
        }

        private void UpdateMotionProbe(Camera camera, float now)
        {
            Vector3 cameraPosition = camera.transform.position;
            float interval = Mathf.Max(0.05f, ProbeInterval);
            for (int i = 0; i < _active.Count; i++)
            {
                ExplosionInstance instance = _active[i];
                float range = Vector3.Distance(
                    cameraPosition,
                    instance.Position);
                instance.RangeToCamera = range;
                if (instance.RangeMin <= 0f || range < instance.RangeMin)
                {
                    instance.RangeMin = range;
                }

                if (range > instance.RangeMax)
                {
                    instance.RangeMax = range;
                }

                // Any position change that was not written through the
                // anchor path is an external mutation. Surface it instead
                // of letting the mask quietly drift.
                float drift = Vector3.Distance(
                    instance.Position,
                    instance.AnchorPosition);
                if (drift > instance.MaxDrift)
                {
                    instance.MaxDrift = drift;
                }

                if (drift > 0.5f)
                {
                    LogAnchorMutation(
                        instance,
                        "external",
                        instance.AnchorPosition,
                        now);
                    instance.AnchorPosition = instance.Position;
                }

                if (instance.ProbeTime <= 0f)
                {
                    instance.ProbePosition = instance.Position;
                    instance.ProbeCamera = cameraPosition;
                    instance.ProbeTime = now;
                    continue;
                }

                float deltaTime = now - instance.ProbeTime;
                if (deltaTime < interval)
                {
                    continue;
                }

                Vector3 worldDelta =
                    instance.Position - instance.ProbePosition;
                Vector3 cameraDelta =
                    cameraPosition - instance.ProbeCamera;
                instance.DeltaWorld = worldDelta / deltaTime;
                instance.DeltaCamera = cameraDelta / deltaTime;
                instance.Coupling =
                    worldDelta.magnitude < 0.01f ||
                    cameraDelta.magnitude < 0.01f
                        ? 0f
                        : Vector3.Dot(
                              worldDelta.normalized,
                              cameraDelta.normalized) *
                          (worldDelta.magnitude /
                           cameraDelta.magnitude);

                instance.ProbePosition = instance.Position;
                instance.ProbeCamera = cameraPosition;
                instance.ProbeTime = now;
            }
        }

        private void LogAnchorMutation(
            ExplosionInstance instance,
            string cause,
            Vector3 from,
            float now)
        {
            if (instance == null)
            {
                return;
            }

            _anchorLog[_anchorLogNext] = new AnchorMutation
            {
                Time = now,
                Cause = cause,
                Root = instance.Root != null
                    ? instance.Root.name
                    : "none",
                From = from,
                To = instance.Position,
                Delta = Vector3.Distance(from, instance.Position)
            };
            _anchorLogNext = (_anchorLogNext + 1) % AnchorLogCapacity;
            if (_anchorLogCount < AnchorLogCapacity)
            {
                _anchorLogCount++;
            }

            instance.AnchorMutations++;
            instance.AnchorLastCause = cause;
        }

        private void LogEvent(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            if (_events.Count >= EventCapacity)
            {
                _events.RemoveAt(0);
            }

            _events.Add(message);
        }

        private static bool IsWaveSource(string source)
        {
            return !string.IsNullOrEmpty(source) &&
                   source.StartsWith(
                       "Shockwave:",
                       StringComparison.Ordinal);
        }

        private static void BindPrefabSources(
            ExplosionInstance instance)
        {
            if (instance == null || instance.PrefabRoot == null)
            {
                return;
            }

            ExplosionPrefab.CollectSources(
                instance.PrefabRoot,
                instance.PrefabSources);
            instance.PrefabBound = instance.PrefabSources.Count > 0;
            instance.PrefabLight =
                instance.PrefabRoot.GetComponentInChildren<Light>(
                    true);

            float lifetime = 0f;
            for (int i = 0; i < instance.PrefabSources.Count; i++)
            {
                ParticleSystem system =
                    instance.PrefabSources[i].System;
                if (system == null)
                {
                    continue;
                }

                ParticleSystem.MainModule main = system.main;
                float value = main.duration +
                    main.startLifetime.constantMax;
                if (value > lifetime)
                {
                    lifetime = value;
                }
            }

            instance.PrefabLifetime = Mathf.Max(lifetime, 0.5f);
        }

        // Visual sources are better anchors than emitters. Audio objects
        // sit on a container pivot, which can be tens of metres from the
        // fireball the player is looking at.
        private static int AnchorRank(string source)
        {
            if (string.IsNullOrEmpty(source))
            {
                return 0;
            }

            if (source.StartsWith("Warhead", StringComparison.Ordinal))
            {
                return 4;
            }

            if (source.StartsWith("Particles", StringComparison.Ordinal))
            {
                return 3;
            }

            if (source.StartsWith("Shockwave", StringComparison.Ordinal))
            {
                return 1;
            }

            if (source.StartsWith(
                    "ExplosionAudio",
                    StringComparison.Ordinal))
            {
                return 1;
            }

            return 0;
        }

        public ExplosionInstance Register(
            float yieldKg,
            Vector3 position,
            Vector3 normal,
            ExplosionSurface surface,
            string source,
            Transform root,
            float now,
            Shockwave wave = null)
        {
            yieldKg = ExplosionProfile.YieldKg(yieldKg);
            root = ExplosionIdentity.ResolveEffectRoot(root);
            bool unitBound = ExplosionIdentity.TryResolveUnit(
                root,
                out _);

            string rootName = root != null
                ? root.name
                : string.Empty;
            float hookYieldKg = yieldKg;
            float catalogVisualYieldKg =
                ExplosionPrefab.BaselineVisualYieldKg(rootName);
            float visualYieldKg = catalogVisualYieldKg > 0f
                ? ExplosionProfile.YieldKg(catalogVisualYieldKg)
                : hookYieldKg;
            float catalogBlastYieldKg =
                ExplosionPrefab.BaselineBlastYieldKg(rootName);
            float blastYieldKg = catalogBlastYieldKg > 0f
                ? ExplosionProfile.YieldKg(catalogBlastYieldKg)
                : hookYieldKg;
            ExplosionRole role =
                ExplosionPrefab.RoleForRoot(rootName);

            ExplosionInstance merge = FindMerge(
                visualYieldKg,
                position,
                root,
                now);
            if (merge != null)
            {
                bool stronger =
                    visualYieldKg > merge.YieldKg * 1.01f;
                if (stronger)
                {
                    merge.YieldKg = visualYieldKg;
                    merge.Role = role;
                    merge.Surface = surface;
                    merge.Profile = ProfileForEvent(
                        visualYieldKg,
                        surface,
                        role);
                    merge.Normal = normal.sqrMagnitude > 0.01f
                        ? normal.normalized
                        : Vector3.up;
                    if (root != null && !merge.UnitBound)
                    {
                        merge.Root = root;
                    }
                }

                if (merge.BlastYieldKg <= 0.01f ||
                    (stronger && catalogBlastYieldKg > 0f))
                {
                    merge.BlastYieldKg = blastYieldKg;
                }

                // A shockwave transform moves as the wave expands and its
                // synthetic yield dwarfs the real event, so it must never
                // relocate an existing anchor. A real warhead event may
                // replace a wave anchor once, at close range.
                bool incomingWave = IsWaveSource(source);
                bool existingWave = IsWaveSource(merge.AnchorSource);
                float anchorGap = Vector3.Distance(
                    position,
                    merge.Position);
                int incomingRank = AnchorRank(source);
                bool betterSource = incomingRank > merge.AnchorRank &&
                    anchorGap <= 25f &&
                    now - merge.StartTime <= 2f;
                bool reanchor = !merge.UnitBound &&
                    !incomingWave &&
                    (stronger ||
                     (existingWave && anchorGap <= 100f) ||
                     betterSource);
                if (reanchor && anchorGap > 0.05f)
                {
                    Vector3 from = merge.Position;
                    merge.Position = position;
                    merge.AnchorPosition = position;
                    merge.AnchorSource = string.IsNullOrEmpty(source)
                        ? "unknown"
                        : source;
                    merge.AnchorRank = Mathf.Max(
                        merge.AnchorRank,
                        incomingRank);
                    merge.AnchorLockTime = now;
                    LogAnchorMutation(
                        merge,
                        betterSource && !stronger
                            ? "anchor-source"
                            : "merge-stronger",
                        from,
                        now);
                }

                if (root != null)
                {
                    merge.RootIds.Add(root.GetInstanceID());
                    if (merge.Root == null)
                    {
                        merge.Root = root;
                    }

                    if (merge.PrefabRoot == null &&
                        merge.PrefabSources.Count == 0)
                    {
                        merge.PrefabRoot = root;
                        merge.PrefabName = root.name;
                        BindPrefabSources(merge);
                    }
                }

                if (merge.Wave == null && wave != null)
                {
                    merge.Wave = wave;
                }

                merge.MergedEvents++;
                _mergedCount++;
                if (anchorGap > merge.MaxMergeDistance)
                {
                    merge.MaxMergeDistance = anchorGap;
                }
                LogEvent(
                    now.ToString("0.0") +
                    " merge #" + merge.Id +
                    " " + (source ?? "?") +
                    " d=" + anchorGap.ToString("0.0") +
                    " y=" + ExplosionProfile.YieldLabel(visualYieldKg) +
                    " b=" + ExplosionProfile.YieldLabel(blastYieldKg) +
                    " role=" + role +
                    (reanchor ? " reanchor" : string.Empty));
                _lastReject = "merged";
                return merge;
            }

            int maxActive = MaxActive;
            if (_active.Count >= maxActive)
            {
                _active.RemoveAt(0);
                _capped++;
            }

            ExplosionProfile profile = ProfileForEvent(
                visualYieldKg,
                surface,
                role);
            if (profile.Strategic && MaxStrategic > 0)
            {
                int strategic = 0;
                int oldestStrategic = -1;
                for (int i = 0; i < _active.Count; i++)
                {
                    if (_active[i].Profile.Strategic)
                    {
                        strategic++;
                        if (oldestStrategic < 0)
                        {
                            oldestStrategic = i;
                        }
                    }
                }

                if (strategic >= MaxStrategic &&
                    oldestStrategic >= 0)
                {
                    _active.RemoveAt(oldestStrategic);
                    _capped++;
                }
            }

            ExplosionInstance instance = new ExplosionInstance
            {
                Id = _nextId++,
                Root = root,
                Position = position,
                Normal = normal.sqrMagnitude > 0.01f
                    ? normal.normalized
                    : Vector3.up,
                YieldKg = visualYieldKg,
                BlastYieldKg = blastYieldKg,
                Role = role,
                Surface = surface,
                Profile = profile,
                StartTime = now,
                Seed = UnityEngine.Random.Range(1f, 9999f),
                Wave = wave,
                Source = string.IsNullOrEmpty(source)
                    ? "unknown"
                    : source,
                AnchorPosition = position,
                AnchorSource = string.IsNullOrEmpty(source)
                    ? "unknown"
                    : source,
                AnchorRank = AnchorRank(source),
                AnchorLockTime = now,
                AnchorLastCause = "register",
                UnitBound = unitBound,
                RangeMin = 0f,
                RangeMax = 0f,
                PrefabRoot = root,
                PrefabName = root != null
                    ? root.name
                    : "none",
                PrefabBound = root != null
            };
            _active.Add(instance);
            if (root != null)
            {
                instance.RootIds.Add(root.GetInstanceID());
            }
            BindPrefabSources(instance);
            _totalRegistered++;
            LogEvent(
                now.ToString("0.0") +
                " new #" + instance.Id +
                " " + instance.Source +
                " " + ExplosionProfile.YieldLabel(visualYieldKg) +
                " b=" + ExplosionProfile.YieldLabel(blastYieldKg) +
                " role=" + role +
                " @" + position.ToString("0") +
                (unitBound ? " unit" : string.Empty));
            _scanRegistered++;
            if (instance.Source.StartsWith(
                    "UnknownParticles",
                    StringComparison.Ordinal))
            {
                _unknownRegistered++;
            }
            _lastSource = instance.Source;
            _lastRootName = root != null
                ? root.name
                : "none";
            _lastYieldKg = visualYieldKg;
            _lastBlastYieldKg = blastYieldKg;
            _lastRole = role;
            _lastSurface = surface;
            _lastClass = profile.Class;
            _lastPosition = position;
            _lastDetails.Length = 0;
            _lastDetails.Append(instance.Source)
                .Append(" ")
                .Append(ExplosionProfile.YieldLabel(visualYieldKg))
                .Append(" ")
                .Append(ExplosionProfile.SurfaceName(surface));
            if (DebugLog)
            {
                _log?.Invoke(
                    "Cauliflower explosion: " +
                    _lastDetails +
                    " at " +
                    position.ToString("0.0") +
                    " class=" +
                    ExplosionProfile.ClassName(profile.Class));
            }

            return instance;
        }

        private ExplosionInstance FindMerge(
            float yieldKg,
            Vector3 position,
            Transform root,
            float now)
        {
            return FindMerge(
                yieldKg,
                position,
                root,
                now,
                MergeKind.Blast);
        }

        private ExplosionInstance FindMerge(
            float yieldKg,
            Vector3 position,
            Transform root,
            float now,
            MergeKind kind)
        {
            float baseRadius = MergeRadius(yieldKg);
            float baseWindow = kind == MergeKind.Child ? 2f : 0.75f;
            ExplosionInstance best = null;
            float bestDistance = float.MaxValue;
            bool bestRelated = false;

            for (int i = 0; i < _active.Count; i++)
            {
                ExplosionInstance existing = _active[i];
                if (existing.Profile == null)
                {
                    continue;
                }

                bool same = root != null &&
                            existing.Root != null &&
                            root == existing.Root;
                bool related = same ||
                    (root != null &&
                     existing.Root != null &&
                     (root.IsChildOf(existing.Root) ||
                      existing.Root.IsChildOf(root)));

                float allowed = baseRadius;
                float window = baseWindow;
                if (same)
                {
                    allowed = SameRootRadius(yieldKg);
                    window = kind == MergeKind.Child ? 1.5f : 0.5f;
                }
                else if (related)
                {
                    allowed = ParentChildRadius(yieldKg);
                    window = kind == MergeKind.Child ? 2f : 1f;
                }
                else if (kind == MergeKind.Child)
                {
                    allowed = 60f;
                    window = 2f;
                }

                if (StrictMerge)
                {
                    // A group cannot absorb an event outside its own
                    // visible extent.
                    allowed = Mathf.Min(
                        allowed,
                        existing.Profile.SmokeRadius * 1.5f + 10f);

                    // Runaway guard: a group that already merged a lot
                    // gets progressively harder to grow.
                    if (existing.MergedEvents >= 8)
                    {
                        allowed *= 0.6f;
                    }
                }
                else
                {
                    // Legacy behaviour, kept only for A/B comparison.
                    if (same || related)
                    {
                        allowed = 100000f;
                        window = 6f;
                    }
                }

                if (now - existing.StartTime > window)
                {
                    if (related)
                    {
                        _mergeBlockedSameRoot++;
                    }
                    else
                    {
                        _mergeBlockedTime++;
                    }

                    continue;
                }

                float distance = Vector3.Distance(
                    position,
                    existing.Position);
                if (distance > allowed)
                {
                    if (related)
                    {
                        _mergeBlockedSameRoot++;
                    }
                    else
                    {
                        _mergeBlockedDistance++;
                    }

                    if (_mergeBlockLogCount < 40 &&
                        distance <= allowed * 2f)
                    {
                        _mergeBlockLogCount++;
                        LogEvent(
                            now.ToString("0.0") +
                            " blocked #" + existing.Id +
                            (related ? " root" : " dist") +
                            " d=" + distance.ToString("0.0") +
                            "/" + allowed.ToString("0.0"));
                    }

                    continue;
                }

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = existing;
                    bestRelated = related;
                }
            }

            if (best != null && bestRelated)
            {
                _mergeAcceptedSameRoot++;
            }

            return best;
        }

        private ExplosionInstance FindChildGroup(
            Vector3 position,
            Transform root,
            float now)
        {
            return FindMerge(
                Mathf.Max(0.5f, UnknownYieldKg),
                position,
                root,
                now,
                MergeKind.Child);
        }

        private static bool IsStrongerGroup(
            ExplosionInstance candidate,
            ExplosionInstance current)
        {
            if (candidate == null || current == null)
            {
                return candidate != null;
            }

            if (candidate.Profile.Class != current.Profile.Class)
            {
                return candidate.Profile.Class > current.Profile.Class;
            }

            if (!Mathf.Approximately(
                    candidate.YieldKg,
                    current.YieldKg))
            {
                return candidate.YieldKg > current.YieldKg;
            }

            if (candidate.MergedEvents != current.MergedEvents)
            {
                return candidate.MergedEvents >
                       current.MergedEvents;
            }

            return candidate.Fireball > current.Fireball;
        }

        private static float SameRootRadius(float yieldKg)
        {
            if (yieldKg <= 25f)
            {
                return 18f;
            }

            if (yieldKg <= 250f)
            {
                return 22f;
            }

            if (yieldKg <= 2000f)
            {
                return 28f;
            }

            if (yieldKg <= 20000f)
            {
                return 36f;
            }

            return 50f;
        }

        private static float ParentChildRadius(float yieldKg)
        {
            if (yieldKg <= 25f)
            {
                return 40f;
            }

            if (yieldKg <= 250f)
            {
                return 50f;
            }

            if (yieldKg <= 2000f)
            {
                return 65f;
            }

            if (yieldKg <= 20000f)
            {
                return 80f;
            }

            return 100f;
        }

        private static float MergeRadius(float yieldKg)
        {
            if (yieldKg <= 25f)
            {
                return 25f;
            }

            if (yieldKg <= 250f)
            {
                return 35f;
            }

            if (yieldKg <= 2000f)
            {
                return 45f;
            }

            if (yieldKg <= 20000f)
            {
                return 60f;
            }

            return 80f;
        }

        private void DrainEvents(float now)        {
            while (ExplosionEventHooks.Pending.Count > 0)
            {
                ExplosionEvent explosionEvent =
                    ExplosionEventHooks.Pending.Dequeue();
                float eventTime = explosionEvent.Time > 0f
                    ? explosionEvent.Time
                    : now;
                Register(
                    explosionEvent.YieldKg,
                    explosionEvent.Position,
                    explosionEvent.Normal,
                    explosionEvent.Surface,
                    explosionEvent.Source,
                    explosionEvent.Root,
                    eventTime);
            }
        }

        private void ScanScene(float now)
        {
            Shockwave[] waves =
                UnityEngine.Object.FindObjectsByType<Shockwave>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < waves.Length; i++)
            {
                Shockwave wave = waves[i];
                if (wave == null ||
                    !wave.isActiveAndEnabled ||
                    wave.transform == null)
                {
                    continue;
                }

                Transform effectRoot =
                    ExplosionIdentity.ResolveEffectRoot(wave.transform);
                int rootId = effectRoot != null
                    ? effectRoot.GetInstanceID()
                    : wave.GetInstanceID();
                if (_seenRoots.ContainsKey(rootId))
                {
                    ExplosionInstance existing = FindMerge(
                        0.5f,
                        wave.transform.position,
                        effectRoot,
                        now);
                    if (existing != null &&
                        existing.Wave == null)
                    {
                        existing.Wave = wave;
                    }

                    continue;
                }

                _seenRoots[rootId] = now;
                // A wave that has already propagated is no longer at the
                // blast origin; registering it would anchor the group to a
                // moving transform.
                float waveRadius = ReadShockwaveRadius(wave);
                float wavePropagation =
                    ReadShockwavePropagation(wave);
                if (waveRadius > 0.1f &&
                    wavePropagation > waveRadius * 0.25f)
                {
                    continue;
                }

                float yieldKilotons = ReadShockwaveYield(wave);
                Register(
                    Mathf.Max(0.1f, yieldKilotons * 1000000f),
                    wave.transform.position,
                    Vector3.up,
                    InferSurface(wave.transform.position, false, false),
                    "Shockwave:" + wave.name,
                    effectRoot,
                    now,
                    wave);
            }

            ExplosionAudio[] audios =
                UnityEngine.Object.FindObjectsByType<ExplosionAudio>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < audios.Length; i++)
            {
                ExplosionAudio audio = audios[i];
                if (audio == null ||
                    !audio.isActiveAndEnabled ||
                    audio.transform == null)
                {
                    continue;
                }

                Transform effectRoot =
                    ExplosionIdentity.ResolveEffectRoot(audio.transform);
                int rootId = effectRoot != null
                    ? effectRoot.GetInstanceID()
                    : audio.GetInstanceID();
                if (_seenRoots.ContainsKey(rootId))
                {
                    continue;
                }

                _seenRoots[rootId] = now;
                float yieldKg = Mathf.Max(1f, ReadAudioYield(audio));
                Register(
                    yieldKg,
                    audio.transform.position,
                    Vector3.up,
                    InferSurface(audio.transform.position, false, false),
                    "ExplosionAudio:" + audio.name,
                    effectRoot,
                    now);
            }
        }

        private static readonly string[] ExplosionParticleTerms =
        {
            "explosion",
            "fireball",
            "detonation",
            "mushroom",
            "blast"
        };

        private void ScanExplosionParticles(float now)
        {
            ParticleSystemRenderer[] renderers =
                UnityEngine.Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                ParticleSystemRenderer renderer = renderers[i];
                if (renderer == null ||
                    !renderer.enabled ||
                    !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (!ExplosionIdentity.NameChainContainsAny(
                        renderer.transform,
                        6,
                        ExplosionParticleTerms))
                {
                    continue;
                }

                Transform root =
                    ExplosionIdentity.ResolveEffectRoot(renderer.transform);
                if (root == null)
                {
                    continue;
                }

                int rootId = root.GetInstanceID();
                if (_seenRoots.ContainsKey(rootId))
                {
                    continue;
                }

                string chain = ExplosionIdentity.NameChain(
                    renderer.transform,
                    6);
                _seenRoots[rootId] = now;
                if (ExplosionIdentity.IsChildEffectRoot(root.name))
                {
                    ExplosionInstance parent = FindChildGroup(
                        root.position,
                        root,
                        now);
                    if (parent != null)
                    {
                        parent.RootIds.Add(rootId);
                        parent.MergedEvents++;
                        _mergedCount++;
                        _childMerged++;
                    }
                    else
                    {
                        _childRejected++;
                    }

                    continue;
                }

                float yieldKg = ParseYield(chain);
                bool unknown = !ExplosionIdentity.HasExplosionTerm(
                    root.name);
                if (unknown && !UnknownScan)
                {
                    // Still claim unknown child effect roots that are part
                    // of an existing blast, so the legacy fire mask cannot
                    // draw them on top of the group mask.
                    ExplosionInstance group = FindMerge(
                        Mathf.Max(0.5f, UnknownYieldKg),
                        root.position,
                        root,
                        now);
                    if (group != null)
                    {
                        group.RootIds.Add(root.GetInstanceID());
                        group.MergedEvents++;
                        _mergedCount++;
                    }

                    continue;
                }

                if (yieldKg <= 0.01f)
                {
                    yieldKg = Mathf.Max(0.5f, UnknownYieldKg);
                }

                Register(
                    yieldKg,
                    root.position,
                    Vector3.up,
                    InferSurface(root.position, false, false),
                    unknown
                        ? "UnknownParticles:" + root.name
                        : "Particles:" + root.name,
                    root,
                    now);
            }
        }

        private static bool LooksLikeExplosion(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            string lower = name.ToLowerInvariant();
            return lower.Contains("explosion") ||
                   lower.Contains("fireball") ||
                   lower.Contains("detonation") ||
                   lower.Contains("storage") ||
                   lower.Contains("ammo") ||
                   lower.Contains("cookoff");
        }

        private static float ParseYield(string name)
        {
            Match match = YieldPattern.Match(name ?? string.Empty);
            if (!match.Success)
            {
                return 0f;
            }

            float value;
            if (!float.TryParse(
                    match.Groups[1].Value,
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out value))
            {
                return 0f;
            }

            string unit = match.Groups[2].Value.ToLowerInvariant();
            if (unit == "kt")
            {
                return value * 1000000f;
            }

            if (unit == "t")
            {
                return value * 1000f;
            }

            return value;
        }

        private static float ReadShockwaveYield(Shockwave wave)
        {
            if (wave == null || ShockwaveYieldField == null)
            {
                return 0.0001f;
            }

            try
            {
                object value = ShockwaveYieldField.GetValue(wave);
                return value is float yield ? yield : 0.0001f;
            }
            catch
            {
                return 0.0001f;
            }
        }

        internal static float ReadShockwavePropagation(Shockwave wave)
        {
            if (wave == null || ShockwavePropagationField == null)
            {
                return 0f;
            }

            try
            {
                object value = ShockwavePropagationField.GetValue(wave);
                return value is float propagation
                    ? Mathf.Max(0f, propagation)
                    : 0f;
            }
            catch
            {
                return 0f;
            }
        }

        internal static float ReadShockwaveRadius(Shockwave wave)
        {
            if (wave == null || ShockwaveRadiusField == null)
            {
                return 0f;
            }

            try
            {
                object value = ShockwaveRadiusField.GetValue(wave);
                return value is float radius
                    ? Mathf.Max(0f, radius)
                    : 0f;
            }
            catch
            {
                return 0f;
            }
        }

        private static ExplosionProfile ProfileForEvent(
            float visualYieldKg,
            ExplosionSurface surface,
            ExplosionRole role)
        {
            float profileYieldKg = visualYieldKg;
            if ((role == ExplosionRole.Tank ||
                 role == ExplosionRole.Cookoff ||
                 role == ExplosionRole.CookoffFire) &&
                profileYieldKg > 19999f)
            {
                // A cookoff/tank visual can carry a 30 t mushroom, but
                // it must not become a strategic nuke profile.
                profileYieldKg = 19999f;
            }

            return ExplosionProfile.For(profileYieldKg, surface);
        }

        private static float ReadAudioYield(ExplosionAudio audio)
        {
            if (audio == null ||
                ExplosionSoundsField == null ||
                ExplosionSoundYieldField == null)
            {
                return 10f;
            }

            try
            {
                Array sounds =
                    ExplosionSoundsField.GetValue(audio) as Array;
                if (sounds == null || sounds.Length == 0)
                {
                    return 10f;
                }

                float maxYield = 0f;
                for (int i = 0; i < sounds.Length; i++)
                {
                    object sound = sounds.GetValue(i);
                    object value =
                        ExplosionSoundYieldField.GetValue(sound);
                    if (value is float yield)
                    {
                        maxYield = Mathf.Max(maxYield, yield);
                    }
                }

                return maxYield > 0f ? maxYield : 10f;
            }
            catch
            {
                return 10f;
            }
        }

        private static ExplosionSurface InferSurface(
            Vector3 position,
            bool hitArmor,
            bool hitTerrain)
        {
            if (hitArmor)
            {
                return ExplosionSurface.Armor;
            }

            if (hitTerrain)
            {
                return ExplosionSurface.Terrain;
            }

            if (position.y < Datum.LocalSeaY - 0.2f)
            {
                return ExplosionSurface.Underwater;
            }

            if (position.y < Datum.LocalSeaY + 1.5f)
            {
                return ExplosionSurface.Water;
            }

            RaycastHit hit;
            if (Physics.Raycast(
                    position + Vector3.up * 2f,
                    Vector3.down,
                    out hit,
                    250f,
                    ~0,
                    QueryTriggerInteraction.Ignore))
            {
                if (hit.point.y < Datum.LocalSeaY + 0.5f)
                {
                    return ExplosionSurface.Water;
                }

                return ExplosionSurface.Terrain;
            }

            return ExplosionSurface.Air;
        }

        private void PruneSeenRoots(float now)
        {
            _staleRoots.Clear();
            foreach (KeyValuePair<int, float> entry in _seenRoots)
            {
                if (now - entry.Value > 300f)
                {
                    _staleRoots.Add(entry.Key);
                }
            }

            for (int i = 0; i < _staleRoots.Count; i++)
            {
                _seenRoots.Remove(_staleRoots[i]);
            }
        }

        public ReportEntry[] BuildReportEntries()
        {
            List<ReportEntry> entries = new List<ReportEntry>();
            entries.Add(new ReportEntry(
                "Explosion Overhaul",
                "Cauliflower active"));
            entries.Add(new ReportEntry(
                "Explosion Harmony",
                _usingHarmony ? "installed" : "fallback-scan"));
            entries.Add(new ReportEntry(
                "Explosion Active",
                _active.Count.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Total Registered",
                _totalRegistered.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Scan Registered",
                _scanRegistered.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Unknown Registered",
                _unknownRegistered.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Merged Events",
                _mergedCount.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Child Roots Merged",
                _childMerged.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Rejected Child Roots",
                _childRejected.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Capped",
                _capped.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Last Root Path",
                _lastRootName));
            entries.Add(new ReportEntry(
                "Explosion Strategic",
                _lastClass == ExplosionClass.Strategic
                    ? "true"
                    : "false"));
            entries.Add(new ReportEntry(
                "Explosion Last Source",
                _lastSource));
            entries.Add(new ReportEntry(
                "Explosion Last Root",
                _lastRootName));
            entries.Add(new ReportEntry(
                "Explosion Last Reject",
                _lastReject));
            entries.Add(new ReportEntry(
                "Explosion Last Yield Kg",
                _lastYieldKg.ToString("0.##")));
            entries.Add(new ReportEntry(
                "Explosion Last Yield Label",
                ExplosionProfile.YieldLabel(_lastYieldKg)));
            entries.Add(new ReportEntry(
                "Explosion Last Blast Yield Kg",
                _lastBlastYieldKg.ToString("0.##")));
            entries.Add(new ReportEntry(
                "Explosion Last Role",
                _lastRole.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Last Class",
                ExplosionProfile.ClassName(_lastClass)));
            entries.Add(new ReportEntry(
                "Explosion Last Surface",
                ExplosionProfile.SurfaceName(_lastSurface)));
            entries.Add(new ReportEntry(
                "Explosion Last Test",
                ExplosionProfile.TestLabel(_lastYieldKg)));
            entries.Add(new ReportEntry(
                "Explosion Last Age",
                _lastAge.ToString("0.00")));
            entries.Add(new ReportEntry(
                "Explosion Last Position",
                _lastPosition.ToString("0.0")));
            entries.Add(new ReportEntry(
                "Explosion Flash",
                _flash.ToString("0.000")));
            entries.Add(new ReportEntry(
                "Explosion Exposure EV",
                _exposureEv.ToString("0.00")));
            entries.Add(new ReportEntry(
                "Explosion Core",
                _core.ToString("0.000")));
            entries.Add(new ReportEntry(
                "Explosion Smoke",
                _smoke.ToString("0.000")));
            entries.Add(new ReportEntry(
                "Explosion Dust",
                _dust.ToString("0.000")));
            entries.Add(new ReportEntry(
                "Explosion Shock",
                _shock.ToString("0.000")));
            entries.Add(new ReportEntry(
                "Explosion Shockwave Linked",
                _strongest != null && _strongest.ShockwaveLinked
                    ? "true"
                    : "false"));
            entries.Add(new ReportEntry(
                "Explosion Shockwave Radius",
                _strongest != null
                    ? _strongest.ShockwavePropagation.ToString("0.0")
                    : "0"));
            entries.Add(new ReportEntry(
                "Explosion Shockwave Max",
                _strongest != null
                    ? _strongest.ShockwaveRadius.ToString("0.0")
                    : "0"));
            entries.Add(new ReportEntry(
                "Explosion Live Renderers",
                _liveParticleRenderers.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Live Particles",
                _liveParticles.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Scan Ms",
                _lastScanMs.ToString("0.000")));
            entries.Add(new ReportEntry(
                "Explosion Active Names",
                ActiveNames()));
            entries.Add(new ReportEntry(
                "Explosion Active Positions",
                ActivePositions()));
            entries.Add(new ReportEntry(
                "Explosion Active Groups",
                _active.Count.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Strongest Group",
                _strongest != null && _strongest.Root != null
                    ? _strongest.Root.name
                    : "none"));
            entries.Add(new ReportEntry(
                "Explosion Strongest Yield",
                _strongest != null
                    ? ExplosionProfile.YieldLabel(
                        _strongest.YieldKg)
                    : "none"));
            entries.Add(new ReportEntry(
                "Explosion Strongest Class",
                _strongest != null
                    ? ExplosionProfile.ClassName(
                        _strongest.Profile.Class)
                    : "none"));
            entries.Add(new ReportEntry(
                "Explosion Strongest Strategic",
                _strongest != null &&
                _strongest.Profile.Strategic
                    ? "true"
                    : "false"));
            entries.Add(new ReportEntry(
                "Explosion Strongest Merged Events",
                _strongest != null
                    ? _strongest.MergedEvents.ToString()
                    : "0"));
            entries.Add(new ReportEntry(
                "Explosion Strongest Position",
                _strongest != null
                    ? _strongest.Position.ToString("0.0")
                    : "none"));
            entries.Add(new ReportEntry(
                "Explosion Claimed Roots",
                CountClaimedRoots().ToString()));
            entries.Add(new ReportEntry(
                "Explosion Group Budget",
                GroupBudget()));
            entries.Add(new ReportEntry(
                "Explosion Event Log",
                EventLog()));
            entries.Add(new ReportEntry(
                "Explosion Prefab Bound",
                CountPrefabBound().ToString()));
            entries.Add(new ReportEntry(
                "Explosion Prefab Names",
                PrefabNames()));
            entries.Add(new ReportEntry(
                "Explosion Unit-Bound Groups",
                CountUnitBound().ToString()));
            entries.Add(new ReportEntry(
                "Explosion Strict Merge",
                StrictMerge.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Merge Accepted Same-Root",
                _mergeAcceptedSameRoot.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Merge Blocked Same-Root",
                _mergeBlockedSameRoot.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Merge Blocked Distance",
                _mergeBlockedDistance.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Merge Blocked Time",
                _mergeBlockedTime.ToString()));
            entries.Add(new ReportEntry(
                "Explosion Anchor Source",
                _strongest != null
                    ? _strongest.AnchorSource
                    : "none"));
            entries.Add(new ReportEntry(
                "Explosion Anchor Cause",
                _strongest != null
                    ? _strongest.AnchorLastCause
                    : "none"));
            entries.Add(new ReportEntry(
                "Explosion Anchor Mutations",
                _strongest != null
                    ? _strongest.AnchorMutations.ToString()
                    : "0"));
            entries.Add(new ReportEntry(
                "Explosion Anchor Mutation Log",
                AnchorLog()));
            entries.Add(new ReportEntry(
                "Explosion Anchor Max Drift",
                _strongest != null
                    ? _strongest.MaxDrift.ToString("0.00")
                    : "0"));
            entries.Add(new ReportEntry(
                "Explosion Anchor Coupling",
                _strongest != null
                    ? _strongest.Coupling.ToString("0.00")
                    : "0"));
            entries.Add(new ReportEntry(
                "Explosion Anchor D X",
                Axis(_strongest, 0)));
            entries.Add(new ReportEntry(
                "Explosion Anchor D Y",
                Axis(_strongest, 1)));
            entries.Add(new ReportEntry(
                "Explosion Anchor D Z",
                Axis(_strongest, 2)));
            entries.Add(new ReportEntry(
                "Explosion Camera D X",
                CameraAxis(_strongest, 0)));
            entries.Add(new ReportEntry(
                "Explosion Camera D Y",
                CameraAxis(_strongest, 1)));
            entries.Add(new ReportEntry(
                "Explosion Camera D Z",
                CameraAxis(_strongest, 2)));
            entries.Add(new ReportEntry(
                "Explosion Anchor Range Span",
                _strongest != null
                    ? (_strongest.RangeMax -
                       _strongest.RangeMin).ToString("0.0")
                    : "0"));
            entries.Add(new ReportEntry(
                "Explosion Smoke Rise",
                _strongest != null
                    ? _strongest.SmokeRise.ToString("0.0")
                    : "0"));
            entries.Add(new ReportEntry(
                "Explosion Smoke Drift",
                _strongest != null
                    ? _strongest.SmokeDriftMagnitude.ToString("0.0")
                    : "0"));
            entries.Add(new ReportEntry(
                "Explosion Dust Drift",
                _strongest != null
                    ? _strongest.DustDriftMagnitude.ToString("0.0")
                    : "0"));
            entries.Add(new ReportEntry(
                "Explosion Smoke Drift Limit",
                SmokeDriftLimit.ToString("0.00")));
            entries.Add(new ReportEntry(
                "Explosion Puff Drift",
                _strongest != null
                    ? _strongest.SmokeOffsetDelta.magnitude
                        .ToString("0.00")
                    : "0"));
            return entries.ToArray();
        }

        private static string Axis(
            ExplosionInstance instance,
            int index)
        {
            if (instance == null)
            {
                return "0";
            }

            return instance.DeltaWorld[index].ToString("0.00");
        }

        private static string CameraAxis(
            ExplosionInstance instance,
            int index)
        {
            if (instance == null)
            {
                return "0";
            }

            return instance.DeltaCamera[index].ToString("0.00");
        }

        private int CountUnitBound()
        {
            int count = 0;
            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i].UnitBound)
                {
                    count++;
                }
            }

            return count;
        }

        private string AnchorLog()
        {            _anchorLogText.Length = 0;
            int start = (_anchorLogNext - _anchorLogCount +
                         AnchorLogCapacity) % AnchorLogCapacity;
            for (int i = 0; i < _anchorLogCount; i++)
            {
                AnchorMutation entry =
                    _anchorLog[(start + i) % AnchorLogCapacity];
                if (_anchorLogText.Length > 0)
                {
                    _anchorLogText.Append(" | ");
                }

                string root = entry.Root ?? "none";
                if (root.Length > 24)
                {
                    root = root.Substring(0, 24);
                }

                _anchorLogText
                    .Append("t=")
                    .Append(entry.Time.ToString("0.0"))
                    .Append(" ")
                    .Append(entry.Cause)
                    .Append(" ")
                    .Append(root)
                    .Append(" d=")
                    .Append(entry.Delta.ToString("0.0"));
            }

            return _anchorLogText.Length > 0
                ? _anchorLogText.ToString()
                : "none";
        }

        private string GroupBudget()
        {
            _lastDetails.Length = 0;
            for (int i = 0; i < _active.Count; i++)
            {
                ExplosionInstance instance = _active[i];
                if (i > 0)
                {
                    _lastDetails.Append('\n');
                }

                _lastDetails
                    .Append('#')
                    .Append(instance.Id)
                    .Append(' ')
                    .Append(instance.Root != null
                        ? instance.Root.name
                        : "none")
                    .Append(' ')
                    .Append(ExplosionProfile.YieldLabel(
                        instance.YieldKg))
                    .Append(" m")
                    .Append(instance.MergedEvents)
                    .Append(" age=")
                    .Append(instance.Age.ToString("0.0"))
                    .Append(" @")
                    .Append(instance.Position.ToString("0"))
                    .Append(" off=")
                    .Append(Vector3.Distance(
                        instance.Position,
                        instance.AnchorPosition)
                        .ToString("0.0"))
                    .Append(" q=")
                    .Append(instance.CloudQuads)
                    .Append(" ext=")
                    .Append(instance.CloudExtent.ToString("0.0"))
                    .Append(" mm=")
                    .Append(instance.MaxMergeDistance.ToString("0.0"))
                    .Append(" src=")
                    .Append(instance.AnchorSource);
                if (instance.UnitBound)
                {
                    _lastDetails.Append(" unit");
                }
            }

            return _lastDetails.Length > 0
                ? _lastDetails.ToString()
                : "none";
        }

        private string EventLog()
        {
            if (_events.Count == 0)
            {
                return "none";
            }

            _lastDetails.Length = 0;
            for (int i = 0; i < _events.Count; i++)
            {
                if (i > 0)
                {
                    _lastDetails.Append('\n');
                }

                _lastDetails.Append(_events[i]);
            }

            return _lastDetails.ToString();
        }

        private string PrefabNames()
        {
            _lastDetails.Length = 0;
            for (int i = 0; i < _active.Count && i < 8; i++)
            {
                ExplosionInstance instance = _active[i];
                if (i > 0)
                {
                    _lastDetails.Append(" | ");
                }

                _lastDetails
                    .Append(instance.PrefabBound
                        ? instance.PrefabName
                        : "unbound")
                    .Append(" src=")
                    .Append(instance.PrefabSources.Count);
            }

            return _lastDetails.Length > 0
                ? _lastDetails.ToString()
                : "none";
        }

        private int CountPrefabBound()
        {
            int count = 0;
            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i].PrefabBound)
                {
                    count++;
                }
            }

            return count;
        }

        private int CountClaimedRoots()        {
            HashSet<int> roots = new HashSet<int>();
            for (int i = 0; i < _active.Count; i++)
            {
                foreach (int id in _active[i].RootIds)
                {
                    roots.Add(id);
                }
            }

            return roots.Count;
        }

        private string ActivePositions()
        {
            _activeNames.Length = 0;
            for (int i = 0; i < _active.Count && i < 6; i++)
            {
                ExplosionInstance instance = _active[i];
                if (i > 0)
                {
                    _activeNames.Append(" | ");
                }

                _activeNames.Append(instance.Source)
                    .Append(" @")
                    .Append(instance.Position.ToString("0"))
                    .Append(" ")
                    .Append(ExplosionProfile.YieldLabel(
                        instance.YieldKg))
                    .Append(" m")
                    .Append(instance.MergedEvents);
                if (instance.UnitBound)
                {
                    _activeNames.Append(" U");
                }
            }

            return _activeNames.Length > 0
                ? _activeNames.ToString()
                : "none";
        }

        private string ActiveNames()        {
            _activeNames.Length = 0;
            for (int i = 0; i < _active.Count && i < 8; i++)
            {
                ExplosionInstance instance = _active[i];
                if (i > 0)
                {
                    _activeNames.Append(", ");
                }

                _activeNames.Append(instance.Source)
                    .Append("(")
                    .Append(ExplosionProfile.YieldLabel(instance.YieldKg))
                    .Append(",")
                    .Append(ExplosionProfile.SurfaceName(instance.Surface))
                    .Append(",")
                    .Append(instance.Age.ToString("0.0"))
                    .Append("s)");
            }

            return _activeNames.Length > 0
                ? _activeNames.ToString()
                : "none";
        }
    }
}
