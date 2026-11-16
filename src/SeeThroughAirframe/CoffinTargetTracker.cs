using System;
using System.Collections.Generic;
using System.Text;
using NuclearOption.Networking;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class CoffinTargetContact
    {
        public Unit Unit;
        public Aircraft Aircraft;
        public Vector3 Position;
        public string Name = string.Empty;
        public string Type = string.Empty;
        public float Range;
        public bool IsLocked;
        public bool IsPlayer;
        public bool IsFriendly;
        public bool IsAircraft;
        public bool IsGround;
    }

    // Tracks detected air and ground contacts plus friendly units. The map
    // contact list is derived from the local faction's tracking data, the
    // player's radar/EOTS, and the selected target list.
    internal sealed class CoffinTargetTracker
    {
        private const float TrackingRefreshInterval = 0.35f;
        private const float NameRefreshInterval = 2f;

        private readonly List<CoffinTargetContact> _contacts =
            new List<CoffinTargetContact>();
        private readonly List<Unit> _trackedUnits = new List<Unit>();
        private readonly HashSet<int> _trackedIds = new HashSet<int>();
        private readonly HashSet<int> _lockedIds = new HashSet<int>();
        private readonly HashSet<int> _detectorIds = new HashSet<int>();
        private readonly Dictionary<int, string> _nameCache =
            new Dictionary<int, string>();
        private readonly Dictionary<int, bool> _playerCache =
            new Dictionary<int, bool>();
        private readonly Dictionary<int, float> _nameRefreshTimes =
            new Dictionary<int, float>();
        private readonly StringBuilder _nameSummary = new StringBuilder();

        private Aircraft _aircraft;
        private bool _includeUndetected;
        private bool _includeFriendly = true;
        private float _maxRange = 100000f;
        private float _nextTrackingRefresh;
        private float _nextNameRefresh;
        private string _lastError = string.Empty;

        public IReadOnlyList<CoffinTargetContact> Contacts => _contacts;
        public int MarkerCount => _contacts.Count;
        public int AirCount { get; private set; }
        public int GroundCount { get; private set; }
        public int FriendlyCount { get; private set; }
        public string LastError => _lastError;
        public string NameSummary
        {
            get
            {
                _nameSummary.Length = 0;
                int shown = Mathf.Min(_contacts.Count, 10);
                for (int i = 0; i < shown; i++)
                {
                    if (i > 0)
                    {
                        _nameSummary.Append(", ");
                    }

                    CoffinTargetContact contact = _contacts[i];
                    _nameSummary.Append(
                        string.IsNullOrEmpty(contact.Name)
                            ? "?"
                            : contact.Name);
                    if (contact.IsFriendly)
                    {
                        _nameSummary.Append("[F]");
                    }

                    if (contact.IsLocked)
                    {
                        _nameSummary.Append("[LOCK]");
                    }
                }

                return _nameSummary.ToString();
            }
        }

        public void Update(
            Aircraft localAircraft,
            float deltaTime,
            bool includeUndetected,
            bool includeFriendly,
            float maxRange)
        {
            if (localAircraft == null)
            {
                Clear();
                return;
            }

            if (_aircraft != localAircraft)
            {
                Clear();
                _aircraft = localAircraft;
                _includeUndetected = includeUndetected;
                _includeFriendly = includeFriendly;
                _maxRange = Mathf.Max(1000f, maxRange);
                _nextTrackingRefresh = 0f;
                _nextNameRefresh = 0f;
            }
            else
            {
                if (_includeUndetected != includeUndetected ||
                    _includeFriendly != includeFriendly ||
                    Mathf.Abs(_maxRange - maxRange) > 1f)
                {
                    _includeUndetected = includeUndetected;
                    _includeFriendly = includeFriendly;
                    _maxRange = Mathf.Max(1000f, maxRange);
                    _nextTrackingRefresh = 0f;
                }
            }

            _nextTrackingRefresh -= deltaTime;
            if (_nextTrackingRefresh <= 0f)
            {
                _nextTrackingRefresh = TrackingRefreshInterval;
                RefreshTracking(localAircraft);
            }

            _nextNameRefresh -= deltaTime;
            if (_nextNameRefresh <= 0f)
            {
                _nextNameRefresh = NameRefreshInterval;
                RefreshNames();
            }

            UpdateContacts(localAircraft);
        }

        public void Clear()
        {
            _contacts.Clear();
            _trackedUnits.Clear();
            _trackedIds.Clear();
            _lockedIds.Clear();
            _detectorIds.Clear();
            _nameCache.Clear();
            _playerCache.Clear();
            _nameRefreshTimes.Clear();
            _aircraft = null;
            _nextTrackingRefresh = 0f;
            _nextNameRefresh = 0f;
            _lastError = string.Empty;
            AirCount = 0;
            GroundCount = 0;
            FriendlyCount = 0;
        }

        private void RefreshTracking(Aircraft localAircraft)
        {
            _trackedUnits.Clear();
            _trackedIds.Clear();
            _lockedIds.Clear();
            _detectorIds.Clear();

            FactionHQ localHq = localAircraft.MapHQ;
            if (localHq == null && localAircraft.HQ.Value != null)
            {
                localHq = localAircraft.HQ.Value as FactionHQ;
            }

            try
            {
                CollectDetectorContacts(localAircraft, localAircraft.radar);
                CollectDetectorContacts(localAircraft, localAircraft.EOTS);

                if (UnitRegistry.allUnits != null)
                {
                    List<Unit> all = UnitRegistry.allUnits;
                    Vector3 origin = localAircraft.transform.position;
                    for (int i = 0; i < all.Count; i++)
                    {
                        Unit unit = all[i];
                        if (!IsValidUnit(localAircraft, unit))
                        {
                            continue;
                        }

                        float distance = Vector3.Distance(
                            origin,
                            unit.transform.position);
                        if (distance > _maxRange)
                        {
                            continue;
                        }

                        bool friendly = IsFriendly(localHq, unit);
                        bool aircraft = unit is Aircraft;
                        bool locked = _lockedIds.Contains(
                            unit.GetInstanceID());
                        bool detected = friendly ||
                                        _includeUndetected ||
                                        localHq == null ||
                                        locked ||
                                        _detectorIds.Contains(
                                            unit.GetInstanceID());
                        if (!detected && localHq != null)
                        {
                            try
                            {
                                detected =
                                    localHq.IsTargetBeingTracked(unit);
                                if (!detected)
                                {
                                    GlobalPosition known;
                                    detected = localHq.TryGetKnownPosition(
                                        unit,
                                        out known);
                                }
                            }
                            catch
                            {
                                detected = false;
                            }
                        }

                        if (!detected)
                        {
                            continue;
                        }

                        if (friendly && !_includeFriendly &&
                            !locked)
                        {
                            continue;
                        }

                        AddTrackedUnit(unit);
                    }
                }

                // Include the selected target list even if a unit is outside
                // the marker range or has not reached the tracking database.
                if (localAircraft.weaponManager != null)
                {
                    List<Unit> targets = localAircraft.weaponManager.GetTargetList();
                    if (targets != null)
                    {
                        for (int i = 0; i < targets.Count; i++)
                        {
                            Unit unit = targets[i];
                            if (!IsValidUnit(localAircraft, unit))
                            {
                                continue;
                            }

                            AddTrackedUnit(unit);
                            _lockedIds.Add(unit.GetInstanceID());
                        }
                    }
                }

                _lastError = string.Empty;
            }
            catch (Exception exception)
            {
                _lastError = exception.Message;
            }
        }

        private void CollectDetectorContacts(
            Aircraft localAircraft,
            TargetDetector detector)
        {
            if (detector == null || detector.detectedTargets == null)
            {
                return;
            }

            for (int i = 0; i < detector.detectedTargets.Count; i++)
            {
                Unit unit = detector.detectedTargets[i];
                if (IsValidUnit(localAircraft, unit))
                {
                    _detectorIds.Add(unit.GetInstanceID());
                }
            }
        }

        private void AddTrackedUnit(Unit unit)
        {
            if (unit == null)
            {
                return;
            }

            int id = unit.GetInstanceID();
            if (_trackedIds.Add(id))
            {
                _trackedUnits.Add(unit);
            }
        }

        private bool IsValidUnit(Aircraft localAircraft, Unit unit)
        {
            return unit != null &&
                   unit != localAircraft &&
                   !unit.disabled;
        }

        private bool IsFriendly(FactionHQ localHq, Unit unit)
        {
            if (localHq == null || unit == null)
            {
                return false;
            }

            if (unit.MapHQ != null)
            {
                return unit.MapHQ == localHq;
            }

            try
            {
                if (unit.HQ.Value != null)
                {
                    return (unit.HQ.Value as FactionHQ) == localHq;
                }
            }
            catch
            {
                return false;
            }

            return false;
        }

        private void RefreshNames()
        {
            if (_aircraft == null)
            {
                return;
            }

            for (int i = 0; i < _trackedUnits.Count; i++)
            {
                Unit unit = _trackedUnits[i];
                if (unit == null)
                {
                    continue;
                }

                int id = unit.GetInstanceID();
                Aircraft aircraft = unit as Aircraft;
                string name = string.Empty;
                bool isPlayer = false;
                if (aircraft != null)
                {
                    try
                    {
                        Player player = aircraft.Player;
                        if (player == null &&
                            aircraft.playerRef.Player != null)
                        {
                            player = aircraft.playerRef.Player;
                        }

                        if (player != null)
                        {
                            name = player.GetDisplayName(
                                PlayerNameContext.Other);
                            isPlayer = !string.IsNullOrEmpty(name);
                        }
                    }
                    catch
                    {
                        name = string.Empty;
                    }
                }

                if (string.IsNullOrEmpty(name))
                {
                    name = unit.definition != null
                        ? unit.definition.unitName
                        : unit.unitName;
                }

                if (string.IsNullOrEmpty(name))
                {
                    name = unit is Aircraft ? "AIRCRAFT" : "GROUND";
                }

                _nameCache[id] = isPlayer
                    ? name
                    : name.ToUpperInvariant();
                _playerCache[id] = isPlayer;
                _nameRefreshTimes[id] = Time.unscaledTime;
            }
        }

        private void UpdateContacts(Aircraft localAircraft)
        {
            _contacts.Clear();
            AirCount = 0;
            GroundCount = 0;
            FriendlyCount = 0;
            FactionHQ localHq = localAircraft.MapHQ;
            if (localHq == null && localAircraft.HQ.Value != null)
            {
                localHq = localAircraft.HQ.Value as FactionHQ;
            }

            Vector3 origin = localAircraft.transform.position;
            for (int i = 0; i < _trackedUnits.Count; i++)
            {
                Unit unit = _trackedUnits[i];
                if (unit == null || unit.disabled)
                {
                    continue;
                }

                int id = unit.GetInstanceID();
                string name;
                if (!_nameCache.TryGetValue(id, out name) ||
                    string.IsNullOrEmpty(name))
                {
                    name = unit.definition != null
                        ? unit.definition.unitName
                        : unit.unitName;
                }

                string type = unit.definition != null
                    ? unit.definition.unitName
                    : unit.unitName;
                Vector3 position = unit.transform.position;
                bool friendly = IsFriendly(localHq, unit);
                bool aircraft = unit is Aircraft;
                CoffinTargetContact contact = new CoffinTargetContact
                {
                    Unit = unit,
                    Aircraft = aircraft ? unit as Aircraft : null,
                    Position = position,
                    Name = name ?? string.Empty,
                    Type = type ?? string.Empty,
                    Range = Vector3.Distance(origin, position),
                    IsLocked = _lockedIds.Contains(id),
                    IsPlayer = _playerCache.ContainsKey(id) &&
                               _playerCache[id],
                    IsFriendly = friendly,
                    IsAircraft = aircraft,
                    IsGround = !aircraft
                };
                _contacts.Add(contact);
                if (aircraft)
                {
                    AirCount++;
                }
                else
                {
                    GroundCount++;
                }

                if (friendly)
                {
                    FriendlyCount++;
                }
            }

            _contacts.Sort((a, b) => a.Range.CompareTo(b.Range));
        }
    }
}
