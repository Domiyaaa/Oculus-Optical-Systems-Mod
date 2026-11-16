using System.Collections.Generic;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal struct PodTargetInfo
    {
        public int Index;
        public Unit Unit;
        public PersistentID Id;
        public string Name;
        public string ClassName;
        public Vector3 Position;
        public Vector3 Velocity;
        public float Radius;
        public float Range;
        public float Bearing;
        public float Elevation;
        public bool Live;
        public bool IsGround;
        public bool IsPrimary;
    }

    internal sealed class PodTargetState
    {
        public Unit Target;
        public PersistentID Id;
        public string Name = string.Empty;
        public string ClassName = "UNK";
        public Vector3 Position;
        public Vector3 Velocity;
        public float Radius = 8f;
        public float Range;
        public float Bearing;
        public float Elevation;
        public bool HasTarget;
        public bool Live;
        public bool Lost;
        public bool IsGround;
        public PodTrackMode Mode = PodTrackMode.None;
        public float LastSeenTime;

        public readonly List<PodTargetInfo> Targets =
            new List<PodTargetInfo>();

        public int PrimaryIndex { get; private set; } = -1;
        public int TargetCount => Targets.Count;
        public Unit PrimaryUnit { get; private set; }
        public bool HasPrimaryLock => _hasPrimaryLock;
        public PersistentID PrimaryId => _primaryId;
        public bool AutoAcquired { get; private set; }
        public int LastAutoCandidateCount { get; private set; }
        public int LastAutoContactFiltered { get; private set; }
        public string TargetSource =>
            AutoAcquired
                ? "auto"
                : (_hasPrimaryLock
                    ? "manual"
                    : (HasTarget && !Lost ? "list" : "none"));

        private PersistentID _primaryId;
        private bool _hasPrimaryLock;
        private PersistentID _lastId;
        private string _lastName = string.Empty;
        private string _lastClass = "UNK";
        private Vector3 _lastPosition;
        private Vector3 _lastVelocity;
        private float _lastRadius = 8f;
        private bool _lastIsGround;
        private bool _hadLiveTarget;
        private bool _lastTargetWasAuto;
        private Unit _autoUnit;
        private float _nextAutoAcquireTime;

        public void Reset()
        {
            Target = null;
            Id = default;
            Name = string.Empty;
            ClassName = "UNK";
            Position = Vector3.zero;
            Velocity = Vector3.zero;
            Radius = 8f;
            Range = 0f;
            Bearing = 0f;
            Elevation = 0f;
            HasTarget = false;
            Live = false;
            Lost = false;
            IsGround = false;
            Mode = PodTrackMode.None;
            LastSeenTime = 0f;
            Targets.Clear();
            PrimaryIndex = -1;
            PrimaryUnit = null;
            _primaryId = default;
            _hasPrimaryLock = false;
            _lastId = default;
            _lastName = string.Empty;
            _lastClass = "UNK";
            _lastPosition = Vector3.zero;
            _lastVelocity = Vector3.zero;
            _lastRadius = 8f;
            _lastIsGround = false;
            _hadLiveTarget = false;
            _lastTargetWasAuto = false;
            _autoUnit = null;
            _nextAutoAcquireTime = 0f;
            AutoAcquired = false;
            LastAutoCandidateCount = 0;
            LastAutoContactFiltered = 0;
        }

        public bool CyclePrimary()
        {
            if (Targets.Count == 0)
            {
                return false;
            }

            int next = _hasPrimaryLock && PrimaryIndex >= 0
                ? (PrimaryIndex + 1) % Targets.Count
                : 0;
            return SelectPrimary(next);
        }

        public bool SelectPrimary(int index)
        {
            if (index < 0 || index >= Targets.Count)
            {
                return false;
            }

            PrimaryIndex = index;
            for (int i = 0; i < Targets.Count; i++)
            {
                PodTargetInfo entry = Targets[i];
                entry.IsPrimary = i == index;
                Targets[i] = entry;
            }

            ApplyPrimaryFromInfo(Targets[index], true);
            _hadLiveTarget = true;
            LastSeenTime = Time.unscaledTime;
            return true;
        }

        public bool ReacquirePrimary()
        {
            if (Targets.Count == 0)
            {
                return false;
            }

            return SelectPrimary(Targets.Count - 1);
        }

        public void Update(
            Aircraft localAircraft,
            Vector3 sensorPosition,
            Vector3 sensorForward,
            float sensorFov,
            bool autoAcquire,
            float autoRange,
            bool autoContactOnly,
            float deltaTime)
        {
            Targets.Clear();
            if (localAircraft == null)
            {
                _autoUnit = null;
                AutoAcquired = false;
                ClearLive();
                return;
            }

            List<Unit> selected = localAircraft.weaponManager != null
                ? localAircraft.weaponManager.GetTargetList()
                : null;
            if (selected != null)
            {
                for (int i = 0; i < selected.Count; i++)
                {
                    Unit unit = selected[i];
                    if (!IsUsableUnit(unit, localAircraft))
                    {
                        continue;
                    }

                    Targets.Add(BuildInfo(
                        localAircraft,
                        sensorPosition,
                        unit,
                        Targets.Count));
                }
            }

            // A manual pod lock stays valid even if the game target list is
            // empty (for example when U locks an auto-acquired unit).
            AddManualPrimary(localAircraft, sensorPosition);

            if (Targets.Count == 0)
            {
                _autoUnit = null;
                if (!_hasPrimaryLock &&
                    autoAcquire &&
                    TryAutoAcquire(
                        localAircraft,
                        sensorPosition,
                        sensorForward,
                        sensorFov,
                        autoRange,
                        autoContactOnly))
                {
                    return;
                }

                AutoAcquired = false;
                LastAutoCandidateCount = 0;
                LastAutoContactFiltered = 0;
                ClearLive();
                ShowLostFallback(localAircraft, sensorPosition);
                return;
            }

            _autoUnit = null;
            AutoAcquired = false;
            LastAutoCandidateCount = 0;
            LastAutoContactFiltered = 0;

            int primaryIndex = -1;
            if (_hasPrimaryLock)
            {
                for (int i = 0; i < Targets.Count; i++)
                {
                    if (IsSameTarget(Targets[i].Unit, PrimaryUnit) ||
                        Targets[i].Id.Equals(_primaryId))
                    {
                        primaryIndex = i;
                        break;
                    }
                }
            }

            if (primaryIndex >= 0)
            {
                PodTargetInfo primary = Targets[primaryIndex];
                primary.IsPrimary = true;
                Targets[primaryIndex] = primary;
                PrimaryIndex = primaryIndex;
                ApplyPrimaryFromInfo(primary, true);
                _hadLiveTarget = true;
                LastSeenTime = Time.unscaledTime;
                return;
            }

            if (!_hasPrimaryLock)
            {
                // Lock the newest selected target exactly once. After this,
                // the pod keeps that target until U/F11 explicitly cycles it.
                SelectPrimary(Targets.Count - 1);
                _hadLiveTarget = true;
                LastSeenTime = Time.unscaledTime;
                return;
            }

            ClearLive();
            ShowLostFallback(localAircraft, sensorPosition);
        }

        private void AddManualPrimary(
            Aircraft localAircraft,
            Vector3 sensorPosition)
        {
            if (!_hasPrimaryLock ||
                !IsUsableUnit(PrimaryUnit, localAircraft))
            {
                return;
            }

            for (int i = 0; i < Targets.Count; i++)
            {
                if (IsSameTarget(Targets[i].Unit, PrimaryUnit) ||
                    Targets[i].Id.Equals(_primaryId))
                {
                    return;
                }
            }

            PodTargetInfo info = BuildInfo(
                localAircraft,
                sensorPosition,
                PrimaryUnit,
                Targets.Count);
            info.IsPrimary = true;
            Targets.Add(info);
        }

        private bool TryAutoAcquire(
            Aircraft localAircraft,
            Vector3 sensorPosition,
            Vector3 sensorForward,
            float sensorFov,
            float autoRange,
            bool autoContactOnly)
        {
            if (autoRange <= 0f)
            {
                return false;
            }

            if (sensorForward.sqrMagnitude < 0.0001f)
            {
                sensorForward = localAircraft.transform.forward;
            }

            sensorForward.Normalize();
            float maxAngle = Mathf.Clamp(sensorFov * 0.4f, 2.5f, 12f);
            Unit candidate = _autoUnit;
            if (candidate != null &&
                (!IsValidAutoCandidate(
                    candidate,
                    localAircraft,
                    sensorPosition,
                    sensorForward,
                    maxAngle,
                    autoRange) ||
                 (autoContactOnly &&
                  !IsRevealedContact(candidate, localAircraft))))
            {
                candidate = null;
            }

            if (candidate == null &&
                Time.unscaledTime >= _nextAutoAcquireTime)
            {
                _nextAutoAcquireTime = Time.unscaledTime + 0.15f;
                candidate = FindAutoCandidate(
                    localAircraft,
                    sensorPosition,
                    sensorForward,
                    maxAngle,
                    autoRange,
                    autoContactOnly);
            }

            if (candidate == null)
            {
                _autoUnit = null;
                return false;
            }

            _autoUnit = candidate;
            PodTargetInfo info = BuildInfo(
                localAircraft,
                sensorPosition,
                candidate,
                0);
            info.IsPrimary = true;
            Targets.Add(info);
            ApplyAutoFromInfo(info);
            _hadLiveTarget = true;
            LastSeenTime = Time.unscaledTime;
            return true;
        }

        private Unit FindAutoCandidate(
            Aircraft localAircraft,
            Vector3 sensorPosition,
            Vector3 sensorForward,
            float maxAngle,
            float maxRange,
            bool autoContactOnly)
        {
            LastAutoCandidateCount = 0;
            LastAutoContactFiltered = 0;
            List<Unit> units = UnitRegistry.allUnits;
            if (units == null)
            {
                return null;
            }

            Unit best = null;
            float bestAngle = float.MaxValue;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (!IsValidAutoCandidate(
                        unit,
                        localAircraft,
                        sensorPosition,
                        sensorForward,
                        maxAngle,
                        maxRange))
                {
                    continue;
                }

                if (autoContactOnly &&
                    !IsRevealedContact(unit, localAircraft))
                {
                    LastAutoContactFiltered++;
                    continue;
                }

                LastAutoCandidateCount++;
                Vector3 delta = GetAimPoint(unit) - sensorPosition;
                float distance = delta.magnitude;
                float angle = Vector3.Angle(sensorForward, delta);
                if (angle < bestAngle - 0.01f ||
                    (Mathf.Abs(angle - bestAngle) <= 0.01f &&
                     distance < bestDistance))
                {
                    best = unit;
                    bestAngle = angle;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private static bool IsValidAutoCandidate(
            Unit unit,
            Aircraft localAircraft,
            Vector3 sensorPosition,
            Vector3 sensorForward,
            float maxAngle,
            float maxRange)
        {
            if (!IsUsableUnit(unit, localAircraft))
            {
                return false;
            }

            try
            {
                if (unit.NetworkHQ == null ||
                    unit.NetworkHQ == localAircraft.NetworkHQ)
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }

            Vector3 delta = GetAimPoint(unit) - sensorPosition;
            float distance = delta.magnitude;
            if (distance > maxRange || distance < 1f)
            {
                return false;
            }

            return Vector3.Angle(sensorForward, delta) <= maxAngle;
        }

        private static bool IsRevealedContact(
            Unit unit,
            Aircraft localAircraft)
        {
            if (unit == null || localAircraft == null)
            {
                return false;
            }

            try
            {
                var hq = localAircraft.NetworkHQ;
                if (hq == null || hq.trackingDatabase == null)
                {
                    // Do not disable auto-acquire if this game build does
                    // not expose the faction tracking database.
                    return true;
                }

                return hq.trackingDatabase.ContainsKey(unit.persistentID);
            }
            catch
            {
                return true;
            }
        }

        private static bool IsUsableUnit(Unit unit, Aircraft localAircraft)
        {
            return unit != null &&
                   unit != localAircraft &&
                   !unit.disabled &&
                   unit.gameObject.activeInHierarchy;
        }

        private void ShowLostFallback(
            Aircraft localAircraft,
            Vector3 sensorPosition)
        {
            if (!_hadLiveTarget)
            {
                return;
            }

            Id = _lastId;
            Name = _lastName;
            ClassName = _lastClass;
            Position = _lastPosition;
            Velocity = _lastVelocity;
            Radius = _lastRadius;
            IsGround = _lastIsGround;
            Lost = true;
            HasTarget = true;
            AutoAcquired = _lastTargetWasAuto;
            Mode = _lastIsGround
                ? PodTrackMode.Area
                : PodTrackMode.Inertial;
            UpdateGeometry(localAircraft, sensorPosition);
        }

        private void ClearLive()
        {
            Target = null;
            Live = false;
            HasTarget = false;
            Lost = false;
            Mode = PodTrackMode.None;
            PrimaryIndex = -1;
            Range = 0f;
            Bearing = 0f;
            Elevation = 0f;
            AutoAcquired = false;
        }

        private static bool IsSameTarget(Unit a, Unit b)
        {
            return a != null && b != null && ReferenceEquals(a, b);
        }

        private static PodTargetInfo BuildInfo(
            Aircraft localAircraft,
            Vector3 sensorPosition,
            Unit unit,
            int index)
        {
            bool isGround;
            string className = Classify(unit, out isGround);
            PodTargetInfo info = new PodTargetInfo
            {
                Index = index,
                Unit = unit,
                Id = unit.persistentID,
                Name = !string.IsNullOrEmpty(unit.unitName)
                    ? unit.unitName
                    : unit.name,
                ClassName = className,
                Position = GetAimPoint(unit),
                Velocity = unit.rb != null
                    ? unit.rb.velocity
                    : Vector3.zero,
                Radius = unit.maxRadius > 0.01f
                    ? unit.maxRadius
                    : 8f,
                Live = true,
                IsGround = isGround,
                IsPrimary = false
            };
            UpdateGeometry(
                localAircraft,
                sensorPosition,
                ref info);
            return info;
        }

        private static Vector3 GetAimPoint(Unit unit)
        {
            Vector3 point = unit.transform.position;
            try
            {
                Vector3 center = unit.GetCenterOfMass();
                if (center.sqrMagnitude > 0.01f)
                {
                    point = center;
                }
            }
            catch
            {
            }

            return point;
        }

        private void ApplyPrimaryFromInfo(PodTargetInfo info, bool live)
        {
            Target = info.Unit;
            PrimaryUnit = info.Unit;
            Id = info.Id;
            _primaryId = info.Id;
            _hasPrimaryLock = true;
            PrimaryIndex = info.Index;
            Name = info.Name;
            ClassName = info.ClassName;
            Position = info.Position;
            Velocity = info.Velocity;
            Radius = info.Radius;
            Range = info.Range;
            Bearing = info.Bearing;
            Elevation = info.Elevation;
            Live = live;
            Lost = !live;
            HasTarget = true;
            IsGround = info.IsGround;
            Mode = PodTrackMode.Point;
            AutoAcquired = false;
            _lastTargetWasAuto = false;
            _lastId = info.Id;
            _lastName = info.Name;
            _lastClass = info.ClassName;
            _lastPosition = info.Position;
            _lastVelocity = info.Velocity;
            _lastRadius = info.Radius;
            _lastIsGround = info.IsGround;
        }

        private void ApplyAutoFromInfo(PodTargetInfo info)
        {
            Target = info.Unit;
            PrimaryUnit = info.Unit;
            Id = info.Id;
            PrimaryIndex = 0;
            Name = info.Name;
            ClassName = info.ClassName;
            Position = info.Position;
            Velocity = info.Velocity;
            Radius = info.Radius;
            Range = info.Range;
            Bearing = info.Bearing;
            Elevation = info.Elevation;
            Live = true;
            Lost = false;
            HasTarget = true;
            IsGround = info.IsGround;
            Mode = PodTrackMode.Point;
            AutoAcquired = true;
            _lastTargetWasAuto = true;
            _lastId = info.Id;
            _lastName = info.Name;
            _lastClass = info.ClassName;
            _lastPosition = info.Position;
            _lastVelocity = info.Velocity;
            _lastRadius = info.Radius;
            _lastIsGround = info.IsGround;
        }

        private static void UpdateGeometry(
            Aircraft localAircraft,
            Vector3 sensorPosition,
            ref PodTargetInfo info)
        {
            Vector3 delta = info.Position - sensorPosition;
            info.Range = delta.magnitude;
            if (localAircraft != null && delta.sqrMagnitude > 0.0001f)
            {
                Vector3 local = Quaternion.Inverse(
                    localAircraft.transform.rotation) * delta.normalized;
                info.Bearing = Mathf.Atan2(local.x, local.z) *
                               Mathf.Rad2Deg;
                info.Elevation = Mathf.Asin(
                    Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg;
            }
        }

        private void UpdateGeometry(
            Aircraft localAircraft,
            Vector3 sensorPosition)
        {
            Vector3 delta = Position - sensorPosition;
            Range = delta.magnitude;
            if (localAircraft != null && delta.sqrMagnitude > 0.0001f)
            {
                Vector3 local = Quaternion.Inverse(
                    localAircraft.transform.rotation) * delta.normalized;
                Bearing = Mathf.Atan2(local.x, local.z) *
                          Mathf.Rad2Deg;
                Elevation = Mathf.Asin(
                    Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg;
            }
            else
            {
                Bearing = 0f;
                Elevation = 0f;
            }
        }

        private static string Classify(Unit unit, out bool ground)
        {
            if (unit is Aircraft)
            {
                ground = false;
                return "AIR";
            }

            if (unit is Ship)
            {
                ground = false;
                return "SEA";
            }

            if (unit is Building)
            {
                ground = true;
                return "BLDG";
            }

            ground = true;
            return "GND";
        }
    }
}
