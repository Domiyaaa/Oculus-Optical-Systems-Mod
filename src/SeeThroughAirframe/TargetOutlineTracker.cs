using System.Collections.Generic;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class TargetOutlineTracker
    {
        private const int MaxTargets = 64;

        private enum TargetClass
        {
            Unknown = 0,
            Aircraft = 1,
            Ground = 2,
            Ship = 3,
            Building = 4
        }

        private sealed class Candidate
        {
            public PersistentID Id;
            public Unit Unit;
            public Vector3 Position;
            public float Radius;
            public bool Live;
            public bool Enemy;
            public TargetClass Class;
            public float Distance;
        }

        private readonly Vector4[] _targetData = new Vector4[MaxTargets];
        private readonly Vector4[] _targetMeta = new Vector4[MaxTargets];
        private readonly List<Candidate> _publishedCandidates =
            new List<Candidate>(MaxTargets);
        private readonly RaycastHit[] _losHits = new RaycastHit[32];
        private float _presentationColorAlpha = 1f;
        private TargetScaleMode _presentationScaleMode;
        private float _presentationSizeScale = 1f;
        private float _presentationScreenSize = 4f;
        private float _presentationMinScreenSize = 0.002f;
        private float _presentationMaxScreenSize = 0.5f;
        private float _presentationMarkerScale = 1f;
        private float _presentationMarkerAspect = 1f;
        private readonly Dictionary<PersistentID, Candidate> _byId =
            new Dictionary<PersistentID, Candidate>();
        private readonly List<Candidate> _candidates = new List<Candidate>();
        private readonly Dictionary<PersistentID, float> _radiusCache =
            new Dictionary<PersistentID, float>();
        private readonly Dictionary<PersistentID, bool> _enemyCache =
            new Dictionary<PersistentID, bool>();
        private readonly Dictionary<PersistentID, TargetClass> _classCache =
            new Dictionary<PersistentID, TargetClass>();
        private readonly Dictionary<PersistentID, float> _lastLiveTime =
            new Dictionary<PersistentID, float>();
        private struct LineOfSightCache
        {
            public bool Visible;
            public float Time;
            public Vector3 Start;
            public Vector3 End;
        }

        private readonly Dictionary<PersistentID, LineOfSightCache> _losCache =
            new Dictionary<PersistentID, LineOfSightCache>();
        private bool _cleared;

        public int ActiveCount => _candidates.Count;

        public bool TryGetNearestLiveUnit(
            Camera camera,
            float viewportMargin,
            out Unit unit)
        {
            unit = null;
            if (camera == null)
            {
                return false;
            }

            float bestDistance = float.MaxValue;
            float margin = Mathf.Clamp(viewportMargin, 0f, 0.2f);
            for (int i = 0; i < _candidates.Count; i++)
            {
                Candidate candidate = _candidates[i];
                if (candidate == null ||
                    !candidate.Live ||
                    candidate.Unit == null)
                {
                    continue;
                }

                Vector3 viewport = camera.WorldToViewportPoint(
                    candidate.Position);
                if (viewport.z <= 0f ||
                    viewport.x < -margin ||
                    viewport.x > 1f + margin ||
                    viewport.y < -margin ||
                    viewport.y > 1f + margin)
                {
                    continue;
                }

                if (candidate.Distance < bestDistance)
                {
                    bestDistance = candidate.Distance;
                    unit = candidate.Unit;
                }
            }

            return unit != null;
        }
        public int PublishedCount { get; private set; }
        public int PublishedLiveCount { get; private set; }
        public int PublishedLastKnownCount { get; private set; }
        public float LastKnownMaxAge { get; private set; }

        public void ResetSession()
        {
            _cleared = true;
            _byId.Clear();
            _candidates.Clear();
            _publishedCandidates.Clear();
            _radiusCache.Clear();
            _enemyCache.Clear();
            _classCache.Clear();
            _lastLiveTime.Clear();
            _losCache.Clear();
            PublishedCount = 0;
            PublishedLiveCount = 0;
            PublishedLastKnownCount = 0;
            Shader.SetGlobalFloat(PilotVisionGlobals.TargetCount, 0f);
            Shader.SetGlobalFloat(PilotVisionGlobals.TargetOpacity, 0f);
        }

        public void BuildDebugInfo(
            List<TargetDebugInfo> results,
            Camera camera)
        {
            if (results == null)
            {
                return;
            }

            results.Clear();
            for (int i = 0; i < _candidates.Count; i++)
            {
                Candidate candidate = _candidates[i];
                if (candidate == null)
                {
                    continue;
                }

                bool onScreen = false;
                if (camera != null)
                {
                    Vector3 viewport = camera.WorldToViewportPoint(
                        candidate.Position);
                    onScreen =
                        viewport.z > 0f &&
                        viewport.x >= 0f && viewport.x <= 1f &&
                        viewport.y >= 0f && viewport.y <= 1f;
                }

                results.Add(
                    new TargetDebugInfo
                    {
                        Name = candidate.Unit != null
                            ? candidate.Unit.name
                            : candidate.Id.ToString(),
                        Class = candidate.Class.ToString(),
                        Distance = candidate.Distance,
                        Live = candidate.Live,
                        Enemy = candidate.Enemy,
                        OnScreen = onScreen
                    });
            }
        }

        public void Reset()
        {
            if (_cleared)
            {
                return;
            }

            _cleared = true;
            _byId.Clear();
            _candidates.Clear();
            _publishedCandidates.Clear();
            PublishedCount = 0;
            PublishedLiveCount = 0;
            PublishedLastKnownCount = 0;
            Shader.SetGlobalFloat(PilotVisionGlobals.TargetCount, 0f);
            Shader.SetGlobalFloat(PilotVisionGlobals.TargetOpacity, 0f);
        }

        public void UpdateGlobals(
            Aircraft localAircraft,
            Camera flirCamera,
            float maxRange,
            int maxCount,
            bool showLastKnown,
            float lastKnownMaxAge,
            TargetMarkingMode markingMode,
            bool enemyAircraft,
            bool enemyGround,
            bool enemyShips,
            bool enemyBuildings,
            bool neutrals,
            bool unknown,
            bool requireLineOfSight,
            float viewportMargin,
            bool enabled,
            float blend,
            Color targetColor,
            float lastKnownOpacity,
            float borderWidth,
            float gap,
            float armLength,
            float rotation,
            float markerOpacity,
            TargetOutlineStyle style,
            float sizeScale,
            TargetScaleMode scaleMode,
            float screenSize,
            float minScreenSize,
            float maxScreenSize,
            float markerScale,
            float markerAspect)
        {
            if (!enabled ||
                blend <= 0.001f ||
                localAircraft == null ||
                flirCamera == null)
            {
                Reset();
                return;
            }

            _cleared = false;
            LastKnownMaxAge = Mathf.Max(0f, lastKnownMaxAge);
            _byId.Clear();
            _candidates.Clear();

            FactionHQ hq = localAircraft.NetworkHQ;
            if (hq != null && markingMode != TargetMarkingMode.ExplicitTargetsOnly)
            {
                foreach (KeyValuePair<PersistentID, TrackingInfo> entry in hq.trackingDatabase)
                {
                    TrackingInfo info = entry.Value;
                    if (info == null)
                    {
                        continue;
                    }

                    Unit unit;
                    bool hasUnit = info.TryGetUnit(out unit) && unit != null && !unit.disabled;
                    bool live = hasUnit && info.Observed();

                    if (ShouldSkipLastKnown(info.id, live, showLastKnown))
                    {
                        continue;
                    }

                    bool enemy;
                    TargetClass targetClass;
                    if (hasUnit)
                    {
                        if (unit == localAircraft ||
                            unit.NetworkHQ == localAircraft.NetworkHQ)
                        {
                            continue;
                        }

                        enemy = unit.NetworkHQ != null;
                        targetClass = Classify(unit);
                        _enemyCache[info.id] = enemy;
                        _classCache[info.id] = targetClass;
                    }
                    else
                    {
                        _enemyCache.TryGetValue(info.id, out enemy);
                        if (!_classCache.TryGetValue(info.id, out targetClass))
                        {
                            targetClass = TargetClass.Unknown;
                        }
                    }

                    if (!IsAllowed(
                            enemy,
                            targetClass,
                            markingMode,
                            enemyAircraft,
                            enemyGround,
                            enemyShips,
                            enemyBuildings,
                            neutrals,
                            unknown))
                    {
                        continue;
                    }

                    Vector3 position = live
                        ? unit.transform.position
                        : info.lastKnownPosition.AsVector3();

                    float radius;
                    if (hasUnit && unit.maxRadius > 0.01f)
                    {
                        radius = unit.maxRadius;
                        _radiusCache[info.id] = radius;
                    }
                    else if (!_radiusCache.TryGetValue(info.id, out radius))
                    {
                        radius = 8f;
                    }

                    AddCandidate(
                        info.id,
                        hasUnit ? unit : null,
                        position,
                        radius,
                        live,
                        enemy,
                        targetClass,
                        flirCamera.transform.position,
                        maxRange);
                }
            }

            List<Unit> knownTargets = localAircraft.weaponManager != null
                ? localAircraft.weaponManager.GetTargetList()
                : null;

            if (knownTargets != null)
            {
                for (int i = 0; i < knownTargets.Count; i++)
                {
                    Unit unit = knownTargets[i];
                    if (unit == null || unit == localAircraft || unit.disabled)
                    {
                        continue;
                    }

                    if (unit.NetworkHQ == localAircraft.NetworkHQ)
                    {
                        continue;
                    }

                    bool enemy = unit.NetworkHQ != null;
                    TargetClass targetClass = Classify(unit);
                    if (!IsAllowed(
                            enemy,
                            targetClass,
                            markingMode,
                            enemyAircraft,
                            enemyGround,
                            enemyShips,
                            enemyBuildings,
                            neutrals,
                            unknown))
                    {
                        continue;
                    }

                    bool live = true;
                    Vector3 position = unit.transform.position;
                    TrackingInfo targetInfo;
                    if (hq != null &&
                        hq.trackingDatabase.TryGetValue(
                            unit.persistentID,
                            out targetInfo) &&
                        targetInfo != null)
                    {
                        live = targetInfo.Observed();
                        if (!live)
                        {
                            position =
                                targetInfo.lastKnownPosition.AsVector3();
                        }
                    }

                    if (ShouldSkipLastKnown(
                            unit.persistentID,
                            live,
                            showLastKnown))
                    {
                        continue;
                    }

                    _enemyCache[unit.persistentID] = enemy;
                    _classCache[unit.persistentID] = targetClass;
                    float radius = unit.maxRadius > 0.01f ? unit.maxRadius : 8f;
                    _radiusCache[unit.persistentID] = radius;
                    AddCandidate(
                        unit.persistentID,
                        unit,
                        position,
                        radius,
                        live,
                        enemy,
                        targetClass,
                        flirCamera.transform.position,
                        maxRange);
                }
            }

            _candidates.Sort(CompareCandidates);

            int limit = Mathf.Clamp(maxCount, 1, MaxTargets);
            int count = 0;
            int publishedLive = 0;
            int publishedLastKnown = 0;
            float halfFovTan = Mathf.Tan(flirCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float aspect = Mathf.Max(flirCamera.aspect, 0.1f);
            float margin = Mathf.Clamp(viewportMargin, 0f, 0.2f);
            _presentationScaleMode = scaleMode;
            _presentationSizeScale = sizeScale;
            _presentationScreenSize = screenSize;
            _presentationMinScreenSize = minScreenSize;
            _presentationMaxScreenSize = maxScreenSize;
            _presentationMarkerScale = markerScale;
            _presentationMarkerAspect = markerAspect;
            _publishedCandidates.Clear();
            for (int i = 0; i < _candidates.Count && count < limit; i++)
            {
                Candidate candidate = _candidates[i];
                Vector3 viewport = flirCamera.WorldToViewportPoint(candidate.Position);
                if (viewport.z <= 0f ||
                    viewport.x < -margin || viewport.x > 1f + margin ||
                    viewport.y < -margin || viewport.y > 1f + margin)
                {
                    continue;
                }

                if (requireLineOfSight &&
                    !HasLineOfSight(candidate, flirCamera, localAircraft))
                {
                    continue;
                }

                float distance = Mathf.Max(candidate.Distance, 1f);
                float worldHalf = candidate.Radius /
                                  Mathf.Max(0.01f, distance * halfFovTan);
                float baseHalf;
                if (scaleMode == TargetScaleMode.ScreenSize)
                {
                    baseHalf = Mathf.Max(0.002f, screenSize) *
                               Mathf.Max(0.05f, markerScale);
                }
                else
                {
                    baseHalf = worldHalf *
                               Mathf.Max(sizeScale, 0.05f) *
                               Mathf.Max(markerScale, 0.05f);
                    if (scaleMode == TargetScaleMode.Hybrid)
                    {
                        baseHalf = Mathf.Clamp(
                            baseHalf,
                            Mathf.Min(minScreenSize, maxScreenSize),
                            Mathf.Max(minScreenSize, maxScreenSize));
                    }
                    else
                    {
                        baseHalf = Mathf.Clamp(baseHalf, 0.002f, 0.5f);
                    }
                }

                float halfHeight = baseHalf;
                float halfWidth = halfHeight /
                                  aspect *
                                  Mathf.Max(0.1f, markerAspect);

                _targetData[count] = new Vector4(viewport.x, viewport.y, halfWidth, halfHeight);
                _targetMeta[count] = new Vector4(candidate.Live ? 1f : 0f, 0f, 0f, 0f);
                _publishedCandidates.Add(candidate);
                count++;
                if (candidate.Live)
                {
                    publishedLive++;
                }
                else
                {
                    publishedLastKnown++;
                }
            }

            PublishedCount = count;
            PublishedLiveCount = publishedLive;
            PublishedLastKnownCount = publishedLastKnown;
            Shader.SetGlobalVectorArray(PilotVisionGlobals.Targets, _targetData);
            Shader.SetGlobalVectorArray(PilotVisionGlobals.TargetMeta, _targetMeta);
            Shader.SetGlobalFloat(PilotVisionGlobals.TargetCount, count);

            Color color = targetColor;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            {
                Color linear = color.linear;
                linear.a = color.a;
                color = linear;
            }
            Shader.SetGlobalColor(PilotVisionGlobals.TargetColor, color);
            _presentationColorAlpha = Mathf.Clamp01(color.a);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetOpacity,
                blend * _presentationColorAlpha);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetLastKnownOpacity,
                Mathf.Clamp01(lastKnownOpacity));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetThickness,
                Mathf.Max(borderWidth, 0.0005f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetGap,
                Mathf.Clamp01(gap));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetArmLength,
                Mathf.Clamp(armLength, 0.05f, 1f));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetRotation,
                rotation);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetMarkerOpacity,
                Mathf.Clamp01(markerOpacity));
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetStyle,
                (float)(int)style);
        }

        /// <summary>
        /// Reproject the already-discovered/published target list for the
        /// current camera pose without running discovery or LOS raycasts.
        /// Called before each FLIR render so brackets stay locked to the
        /// image while TrackIR moves the camera between full updates.
        /// </summary>
        public void Reproject(
            Camera flirCamera,
            float blend,
            float viewportMargin)
        {
            if (_cleared ||
                flirCamera == null ||
                _publishedCandidates.Count == 0 ||
                blend <= 0.001f)
            {
                return;
            }

            float halfFovTan = Mathf.Tan(
                flirCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float aspect = Mathf.Max(flirCamera.aspect, 0.1f);
            float margin = Mathf.Clamp(viewportMargin, 0f, 0.2f);
            int count = 0;
            int publishedLive = 0;
            int publishedLastKnown = 0;
            for (int i = 0;
                 i < _publishedCandidates.Count && count < MaxTargets;
                 i++)
            {
                Candidate candidate = _publishedCandidates[i];
                if (candidate == null)
                {
                    continue;
                }

                Vector3 viewport = flirCamera.WorldToViewportPoint(
                    candidate.Position);
                if (viewport.z <= 0f ||
                    viewport.x < -margin || viewport.x > 1f + margin ||
                    viewport.y < -margin || viewport.y > 1f + margin)
                {
                    continue;
                }

                float distance = Mathf.Max(candidate.Distance, 1f);
                float worldHalf = candidate.Radius /
                                  Mathf.Max(0.01f, distance * halfFovTan);
                float baseHalf;
                if (_presentationScaleMode == TargetScaleMode.ScreenSize)
                {
                    baseHalf = Mathf.Max(0.002f, _presentationScreenSize) *
                               Mathf.Max(0.05f, _presentationMarkerScale);
                }
                else
                {
                    baseHalf = worldHalf *
                               Mathf.Max(_presentationSizeScale, 0.05f) *
                               Mathf.Max(_presentationMarkerScale, 0.05f);
                    if (_presentationScaleMode == TargetScaleMode.Hybrid)
                    {
                        baseHalf = Mathf.Clamp(
                            baseHalf,
                            Mathf.Min(
                                _presentationMinScreenSize,
                                _presentationMaxScreenSize),
                            Mathf.Max(
                                _presentationMinScreenSize,
                                _presentationMaxScreenSize));
                    }
                    else
                    {
                        baseHalf = Mathf.Clamp(baseHalf, 0.002f, 0.5f);
                    }
                }

                float halfHeight = baseHalf;
                float halfWidth = halfHeight /
                                  aspect *
                                  Mathf.Max(0.1f, _presentationMarkerAspect);
                _targetData[count] = new Vector4(
                    viewport.x,
                    viewport.y,
                    halfWidth,
                    halfHeight);
                _targetMeta[count] = new Vector4(
                    candidate.Live ? 1f : 0f,
                    0f,
                    0f,
                    0f);
                count++;
                if (candidate.Live)
                {
                    publishedLive++;
                }
                else
                {
                    publishedLastKnown++;
                }
            }

            PublishedCount = count;
            PublishedLiveCount = publishedLive;
            PublishedLastKnownCount = publishedLastKnown;
            Shader.SetGlobalVectorArray(
                PilotVisionGlobals.Targets,
                _targetData);
            Shader.SetGlobalVectorArray(
                PilotVisionGlobals.TargetMeta,
                _targetMeta);
            Shader.SetGlobalFloat(PilotVisionGlobals.TargetCount, count);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetOpacity,
                blend * _presentationColorAlpha);
        }

        private bool ShouldSkipLastKnown(
            PersistentID id,
            bool live,
            bool showLastKnown)
        {
            if (live)
            {
                _lastLiveTime[id] = Time.unscaledTime;
                return false;
            }

            if (!showLastKnown)
            {
                return true;
            }

            if (LastKnownMaxAge <= 0.001f)
            {
                return false;
            }

            float lastLive;
            if (!_lastLiveTime.TryGetValue(id, out lastLive))
            {
                // First seen as a last-known contact. Hold it for the full
                // configured window instead of dropping it immediately.
                _lastLiveTime[id] = Time.unscaledTime;
                return false;
            }

            return Time.unscaledTime - lastLive > LastKnownMaxAge;
        }

        private static TargetClass Classify(Unit unit)
        {
            if (unit is Aircraft)
            {
                return TargetClass.Aircraft;
            }

            if (unit is GroundVehicle)
            {
                return TargetClass.Ground;
            }

            if (unit is Ship)
            {
                return TargetClass.Ship;
            }

            if (unit is Building)
            {
                return TargetClass.Building;
            }

            return TargetClass.Unknown;
        }

        private static bool IsAllowed(
            bool enemy,
            TargetClass targetClass,
            TargetMarkingMode markingMode,
            bool enemyAircraft,
            bool enemyGround,
            bool enemyShips,
            bool enemyBuildings,
            bool neutrals,
            bool unknown)
        {
            if (targetClass == TargetClass.Unknown)
            {
                return unknown;
            }

            if (!enemy)
            {
                if (!neutrals)
                {
                    return false;
                }

                return markingMode != TargetMarkingMode.EnemyAircraftGroundShips ||
                       targetClass != TargetClass.Building;
            }

            if (markingMode == TargetMarkingMode.EnemyAircraftGroundShips &&
                targetClass == TargetClass.Building)
            {
                return false;
            }

            switch (targetClass)
            {
                case TargetClass.Aircraft:
                    return enemyAircraft;
                case TargetClass.Ground:
                    return enemyGround;
                case TargetClass.Ship:
                    return enemyShips;
                case TargetClass.Building:
                    return enemyBuildings;
                default:
                    return unknown;
            }
        }

        private bool HasLineOfSight(
            Candidate candidate,
            Camera camera,
            Aircraft localAircraft)
        {
            if (candidate == null || camera == null)
            {
                return false;
            }

            Vector3 end = candidate.Position;
            Vector3 start = camera.transform.position +
                            camera.transform.forward *
                            (camera.nearClipPlane + 0.25f);
            float distance = Vector3.Distance(start, end);
            if (distance <= camera.nearClipPlane + 0.3f)
            {
                return true;
            }

            // Line-of-sight raycasts are expensive. Reuse a recent result
            // while the camera and target have barely moved. TrackIR moves
            // the camera every frame, so keep the start-pose tolerance tight.
            float now = Time.unscaledTime;
            LineOfSightCache cached;
            if (_losCache.TryGetValue(candidate.Id, out cached) &&
                now - cached.Time < 0.75f &&
                (cached.Start - start).sqrMagnitude < 0.04f &&
                (cached.End - end).sqrMagnitude < 1f)
            {
                return cached.Visible;
            }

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
                    hitUnit == localAircraft)
                {
                    // Never let the player's own airframe/cockpit occlude
                    // a target for the eye/pod sensor.
                    continue;
                }

                if (hit.distance < nearest)
                {
                    nearest = hit.distance;
                    nearestUnit = hitUnit;
                }
            }

            bool visible =
                nearestUnit == null ||
                (candidate.Unit != null &&
                 nearestUnit == candidate.Unit) ||
                nearest >= distance - 1.5f;

            _losCache[candidate.Id] = new LineOfSightCache
            {
                Visible = visible,
                Time = now,
                Start = start,
                End = end
            };
            return visible;
        }

        private void AddCandidate(
            PersistentID id,
            Unit unit,
            Vector3 position,
            float radius,
            bool live,
            bool enemy,
            TargetClass targetClass,
            Vector3 cameraPosition,
            float maxRange)
        {
            float distance = Vector3.Distance(cameraPosition, position);
            if (distance > maxRange)
            {
                return;
            }

            Candidate existing;
            if (_byId.TryGetValue(id, out existing))
            {
                if (live && !existing.Live)
                {
                    existing.Unit = unit;
                    existing.Position = position;
                    existing.Radius = radius;
                    existing.Live = true;
                    existing.Enemy = enemy;
                    existing.Class = targetClass;
                    existing.Distance = distance;
                }

                return;
            }

            Candidate candidate = new Candidate
            {
                Id = id,
                Unit = unit,
                Position = position,
                Radius = radius,
                Live = live,
                Enemy = enemy,
                Class = targetClass,
                Distance = distance
            };

            _byId.Add(id, candidate);
            _candidates.Add(candidate);
        }

        private static int CompareCandidates(Candidate a, Candidate b)
        {
            return a.Distance.CompareTo(b.Distance);
        }
    }

    internal sealed class TargetDebugInfo
    {
        public string Name;
        public string Class;
        public float Distance;
        public bool Live;
        public bool Enemy;
        public bool OnScreen;
    }
}
