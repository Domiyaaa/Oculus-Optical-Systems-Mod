using System.Collections.Generic;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class TargetOutlineTracker
    {
        private const int MaxTargets = 64;
        private const float CandidateHoldSeconds = 1.5f;
        private const float LineOfSightHoldSeconds = 0.3f;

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
            public bool LineOfSight = true;
            public bool LineOfSightKnown;
            public float LineOfSightBlockedSince = -1f;
            public float LastSeenTime;
            public bool Present;
        }

        private readonly Vector4[] _targetData = new Vector4[MaxTargets];
        private readonly Vector4[] _targetMeta = new Vector4[MaxTargets];
        private readonly Dictionary<PersistentID, Candidate> _byId =
            new Dictionary<PersistentID, Candidate>();
        private readonly List<Candidate> _candidates = new List<Candidate>();
        private readonly Dictionary<PersistentID, float> _radiusCache =
            new Dictionary<PersistentID, float>();
        private readonly Dictionary<PersistentID, bool> _enemyCache =
            new Dictionary<PersistentID, bool>();
        private readonly Dictionary<PersistentID, TargetClass> _classCache =
            new Dictionary<PersistentID, TargetClass>();
        private bool _cleared;
        private bool _collectionInitialized;
        private Aircraft _localAircraft;
        private int _publishedCount;
        private int _publishedLiveCount;
        private int _publishedLastKnownCount;

        public int ActiveCount => _candidates.Count;
        public int PublishedCount => _publishedCount;
        public int PublishedLiveCount => _publishedLiveCount;
        public int PublishedLastKnownCount => _publishedLastKnownCount;
        public float LastPublishTime { get; private set; }
        public float LastMarkerMaxHalf { get; private set; }
        public float LastMarkerZoomScale { get; private set; }

        public int HeldCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _candidates.Count; i++)
                {
                    if (_candidates[i] != null && !_candidates[i].Present)
                    {
                        count++;
                    }
                }

                return count;
            }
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

        public void CopyCandidateUnits(List<Unit> results)
        {
            if (results == null)
            {
                return;
            }

            for (int i = 0; i < _candidates.Count; i++)
            {
                Candidate candidate = _candidates[i];
                if (candidate != null && candidate.Unit != null)
                {
                    results.Add(candidate.Unit);
                }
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
            _radiusCache.Clear();
            _enemyCache.Clear();
            _classCache.Clear();
            _localAircraft = null;
            _publishedCount = 0;
            _publishedLiveCount = 0;
            _publishedLastKnownCount = 0;
            LastPublishTime = 0f;
            Shader.SetGlobalFloat(PilotVisionGlobals.TargetCount, 0f);
            Shader.SetGlobalFloat(PilotVisionGlobals.TargetOpacity, 0f);
            _collectionInitialized = false;
        }

        public void UpdateGlobals(
            Aircraft localAircraft,
            Camera flirCamera,
            float maxRange,
            int maxCount,
            bool showLastKnown,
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
            float markerAspect,
            float zoomScale,
            bool refreshCandidates)
        {
            if (!enabled ||
                blend <= 0.001f ||
                localAircraft == null ||
                flirCamera == null)
            {
                Reset();
                return;
            }

            _localAircraft = localAircraft;
            _cleared = false;
            if (refreshCandidates || !_collectionInitialized)
            {
                CollectCandidates(
                    localAircraft,
                    flirCamera,
                    maxRange,
                    showLastKnown,
                    markingMode,
                    enemyAircraft,
                    enemyGround,
                    enemyShips,
                    enemyBuildings,
                    neutrals,
                    unknown);
                _collectionInitialized = true;
            }
            else
            {
                RefreshCachedPositions(flirCamera);
            }

            PublishTargets(
                flirCamera,
                maxCount,
                requireLineOfSight,
                refreshCandidates,
                viewportMargin,
                blend,
                targetColor,
                lastKnownOpacity,
                borderWidth,
                gap,
                armLength,
                rotation,
                markerOpacity,
                style,
                sizeScale,
                scaleMode,
                screenSize,
                minScreenSize,
                maxScreenSize,
                markerScale,
                markerAspect,
                zoomScale);
        }

        private void CollectCandidates(
            Aircraft localAircraft,
            Camera flirCamera,
            float maxRange,
            bool showLastKnown,
            TargetMarkingMode markingMode,
            bool enemyAircraft,
            bool enemyGround,
            bool enemyShips,
            bool enemyBuildings,
            bool neutrals,
            bool unknown)
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < _candidates.Count; i++)
            {
                Candidate cached = _candidates[i];
                if (cached != null)
                {
                    cached.Present = false;
                }
            }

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

                    if (!live && !showLastKnown)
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

                    _enemyCache[unit.persistentID] = enemy;
                    _classCache[unit.persistentID] = targetClass;
                    float radius = unit.maxRadius > 0.01f ? unit.maxRadius : 8f;
                    _radiusCache[unit.persistentID] = radius;
                    AddCandidate(
                        unit.persistentID,
                        unit,
                        unit.transform.position,
                        radius,
                        true,
                        enemy,
                        targetClass,
                        flirCamera.transform.position,
                        maxRange);
                }
            }

            PruneCandidates(now);
            _candidates.Sort(CompareCandidates);
        }

        private void PruneCandidates(float now)
        {
            for (int i = _candidates.Count - 1; i >= 0; i--)
            {
                Candidate candidate = _candidates[i];
                if (candidate == null)
                {
                    _candidates.RemoveAt(i);
                    continue;
                }

                bool unitLost = candidate.Unit != null &&
                                candidate.Unit.disabled;
                bool expired = !candidate.Present &&
                               now - candidate.LastSeenTime >
                               CandidateHoldSeconds;
                if (unitLost || expired)
                {
                    _byId.Remove(candidate.Id);
                    _candidates.RemoveAt(i);
                }
            }
        }

        private void RefreshCachedPositions(Camera flirCamera)
        {
            if (flirCamera == null)
            {
                return;
            }

            Vector3 cameraPosition = flirCamera.transform.position;
            for (int i = 0; i < _candidates.Count; i++)
            {
                Candidate candidate = _candidates[i];
                if (candidate == null ||
                    candidate.Unit == null ||
                    candidate.Unit.disabled)
                {
                    continue;
                }

                // Unobserved candidates stay at their last known position so
                // a stale contact does not snap around with the live target.
                if (!candidate.Live)
                {
                    continue;
                }

                candidate.Position = candidate.Unit.transform.position;
                candidate.Distance = Vector3.Distance(
                    cameraPosition,
                    candidate.Position);
                if (candidate.Unit.maxRadius > 0.01f)
                {
                    candidate.Radius = candidate.Unit.maxRadius;
                }
            }
        }

        private void PublishTargets(
            Camera flirCamera,
            int maxCount,
            bool requireLineOfSight,
            bool refreshLineOfSight,
            float viewportMargin,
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
            float markerAspect,
            float zoomScale)
        {
            int limit = Mathf.Clamp(maxCount, 1, MaxTargets);
            int count = 0;
            int liveCount = 0;
            int lastKnownCount = 0;
            float halfFovTan = Mathf.Tan(flirCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float aspect = Mathf.Max(flirCamera.aspect, 0.1f);
            float margin = Mathf.Clamp(viewportMargin, 0f, 0.2f);
            float zoomedMaxHalf = Mathf.Clamp(
                Mathf.Max(minScreenSize, maxScreenSize) *
                Mathf.Max(1f, zoomScale / 4f),
                maxScreenSize,
                0.5f);
            LastMarkerMaxHalf = zoomedMaxHalf;
            LastMarkerZoomScale = zoomScale;

            for (int i = 0; i < _candidates.Count && count < limit; i++)
            {
                Candidate candidate = _candidates[i];
                if (candidate.Unit != null && candidate.Unit.disabled)
                {
                    continue;
                }

                Vector3 viewport = flirCamera.WorldToViewportPoint(candidate.Position);
                if (viewport.z <= 0f ||
                    viewport.x < -margin || viewport.x > 1f + margin ||
                    viewport.y < -margin || viewport.y > 1f + margin)
                {
                    continue;
                }

                if (requireLineOfSight)
                {
                    if (refreshLineOfSight ||
                        !candidate.LineOfSightKnown)
                    {
                        bool visible = HasLineOfSight(
                            candidate,
                            flirCamera);
                        candidate.LineOfSightKnown = true;
                        if (visible)
                        {
                            candidate.LineOfSight = true;
                            candidate.LineOfSightBlockedSince = -1f;
                        }
                        else
                        {
                            float now = Time.unscaledTime;
                            if (candidate.LineOfSightBlockedSince < 0f)
                            {
                                candidate.LineOfSightBlockedSince = now;
                            }

                            if (now - candidate.LineOfSightBlockedSince >=
                                LineOfSightHoldSeconds)
                            {
                                candidate.LineOfSight = false;
                            }
                        }
                    }

                    if (!candidate.LineOfSight)
                    {
                        continue;
                    }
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
                            Mathf.Min(minScreenSize, zoomedMaxHalf),
                            Mathf.Max(minScreenSize, zoomedMaxHalf));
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
                if (candidate.Live)
                {
                    liveCount++;
                }
                else
                {
                    lastKnownCount++;
                }

                count++;
            }

            _publishedCount = count;
            _publishedLiveCount = liveCount;
            _publishedLastKnownCount = lastKnownCount;
            LastPublishTime = Time.unscaledTime;
            Shader.SetGlobalVectorArray(PilotVisionGlobals.Targets, _targetData);
            Shader.SetGlobalVectorArray(PilotVisionGlobals.TargetMeta, _targetMeta);
            Shader.SetGlobalFloat(PilotVisionGlobals.TargetCount, count);

            Color color = targetColor;
            Shader.SetGlobalColor(PilotVisionGlobals.TargetColor, color);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.TargetOpacity,
                blend * Mathf.Clamp01(color.a));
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
            Camera camera)
        {
            if (candidate == null || camera == null)
            {
                return false;
            }

            float lift = Mathf.Clamp(candidate.Radius * 0.5f, 0.5f, 2.5f);
            Vector3 end = candidate.Position + Vector3.up * lift;
            Vector3 start = camera.transform.position +
                            camera.transform.forward *
                            (camera.nearClipPlane + 0.5f);

            int mask = ~((1 << OwnAircraftIsolation.PanelLayer) |
                         (1 << OwnAircraftIsolation.CockpitExternalLayer) |
                         (1 << OwnAircraftIsolation.FeedLayer) |
                         (1 << OwnAircraftIsolation.WorldOnlyLayer) |
                         (1 << 5));
            float tolerance = Mathf.Max(1.5f, candidate.Radius * 1.5f);

            for (int attempt = 0; attempt < 4; attempt++)
            {
                float distance = Vector3.Distance(start, end);
                if (distance <= camera.nearClipPlane + 0.3f)
                {
                    return true;
                }

                RaycastHit hit;
                if (!Physics.Linecast(
                        start,
                        end,
                        out hit,
                        mask,
                        QueryTriggerInteraction.Ignore))
                {
                    return true;
                }

                Unit hitUnit = hit.collider != null
                    ? hit.collider.GetComponentInParent<Unit>()
                    : null;
                if (candidate.Unit != null && hitUnit == candidate.Unit)
                {
                    return true;
                }

                if (_localAircraft != null && hitUnit == _localAircraft)
                {
                    Vector3 direction = (end - hit.point).normalized;
                    start = hit.point + direction * 0.1f;
                    continue;
                }

                return hit.distance >= distance - tolerance;
            }

            return false;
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

            float now = Time.unscaledTime;
            Candidate existing;
            if (_byId.TryGetValue(id, out existing))
            {
                if (unit != null)
                {
                    existing.Unit = unit;
                }

                existing.Position = position;
                existing.Radius = radius;
                existing.Live = live;
                existing.Enemy = enemy;
                existing.Class = targetClass;
                existing.Distance = distance;
                existing.Present = true;
                existing.LastSeenTime = now;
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
                Distance = distance,
                Present = true,
                LastSeenTime = now
            };

            _byId.Add(id, candidate);
            _candidates.Add(candidate);
        }

        private static int CompareCandidates(Candidate a, Candidate b)
        {
            if (a.Present != b.Present)
            {
                return a.Present ? -1 : 1;
            }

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
