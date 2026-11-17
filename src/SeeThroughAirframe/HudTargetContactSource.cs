using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using NuclearOption.Networking;
using UnityEngine;

namespace SeeThroughAirframe
{
    // AR Canopy contact source built on the base game HUD markers and the
    // faction tracking database. Contacts are sticky: a marker that misses a
    // base-HUD update is retained at its last known position for a short grace
    // period instead of blinking out.
    internal sealed class HudTargetContactSource
    {
        private const float RefreshInterval = 0.1f;
        private const float NameRefreshInterval = 2f;
        private const float ContactHoldSeconds = 4f;
        private const float ContactStaleSeconds = 0.75f;

        private static readonly FieldInfo MarkerListField =
            typeof(CombatHUD).GetField(
                "markers",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);

        private sealed class Entry
        {
            public Unit Unit;
            public float LastDetectedTime;
            public Vector3 LastKnownPosition;
        }

        private readonly List<HudTargetContact> _contacts =
            new List<HudTargetContact>();
        private readonly Dictionary<int, Entry> _entries =
            new Dictionary<int, Entry>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly HashSet<int> _lockedIds = new HashSet<int>();
        private readonly List<int> _removeIds = new List<int>(64);
        private readonly Dictionary<int, string> _nameCache =
            new Dictionary<int, string>();
        private readonly Dictionary<int, bool> _playerCache =
            new Dictionary<int, bool>();
        private readonly StringBuilder _nameSummary = new StringBuilder();

        private Aircraft _aircraft;
        private bool _includeFriendly = true;
        private float _maxRange = 100000f;
        private float _nextRefresh;
        private float _nextNameRefresh;
        private string _lastError = string.Empty;

        public IReadOnlyList<HudTargetContact> Contacts => _contacts;
        public int MarkerCount => _contacts.Count;
        public int AirCount { get; private set; }
        public int GroundCount { get; private set; }
        public int FriendlyCount { get; private set; }
        public int StaleCount { get; private set; }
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

                    HudTargetContact contact = _contacts[i];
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

                    if (contact.IsStale)
                    {
                        _nameSummary.Append("[HOLD]");
                    }
                }

                return _nameSummary.ToString();
            }
        }

        public void Update(
            Aircraft localAircraft,
            float deltaTime,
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
                _nextRefresh = 0f;
                _nextNameRefresh = 0f;
            }

            _includeFriendly = includeFriendly;
            _maxRange = Mathf.Max(1000f, maxRange);

            _nextRefresh -= deltaTime;
            if (_nextRefresh <= 0f)
            {
                _nextRefresh = RefreshInterval;
                Refresh(localAircraft);
            }

            _nextNameRefresh -= deltaTime;
            if (_nextNameRefresh <= 0f)
            {
                _nextNameRefresh = NameRefreshInterval;
                RefreshNames();
            }

            BuildContacts(localAircraft);
        }

        public void Clear()
        {
            _contacts.Clear();
            _entries.Clear();
            _seen.Clear();
            _lockedIds.Clear();
            _removeIds.Clear();
            _nameCache.Clear();
            _playerCache.Clear();
            _aircraft = null;
            _nextRefresh = 0f;
            _nextNameRefresh = 0f;
            _lastError = string.Empty;
            AirCount = 0;
            GroundCount = 0;
            FriendlyCount = 0;
            StaleCount = 0;
        }

        private void Refresh(Aircraft localAircraft)
        {
            float now = Time.unscaledTime;
            _seen.Clear();
            _lockedIds.Clear();

            FactionHQ hq = GetHq(localAircraft);
            Vector3 origin = localAircraft.transform.position;

            try
            {
                List<Unit> targets = localAircraft.weaponManager != null
                    ? localAircraft.weaponManager.GetTargetList()
                    : null;
                if (targets != null)
                {
                    for (int i = 0; i < targets.Count; i++)
                    {
                        Unit unit = targets[i];
                        if (!IsValidUnit(localAircraft, unit))
                        {
                            continue;
                        }

                        Mark(unit, unit.transform.position, now);
                        _lockedIds.Add(unit.GetInstanceID());
                    }
                }

                // The base game already owns marker creation, detection, and
                // last-known tracking. Mirror its marker list instead of
                // rebuilding contacts from radar scan lists.
                List<HUDUnitMarker> markers = GetMarkers();
                if (markers != null)
                {
                    for (int i = 0; i < markers.Count; i++)
                    {
                        HUDUnitMarker marker = markers[i];
                        if (marker == null)
                        {
                            continue;
                        }

                        Unit unit = marker.unit;
                        if (!IsValidUnit(localAircraft, unit))
                        {
                            continue;
                        }

                        bool friendly = IsFriendly(hq, localAircraft, unit);
                        if (friendly && !_includeFriendly)
                        {
                            continue;
                        }

                        Vector3 position = unit.transform.position;
                        if (marker.outdated && hq != null)
                        {
                            try
                            {
                                GlobalPosition known;
                                if (hq.TryGetKnownPosition(unit, out known))
                                {
                                    position = known.AsVector3();
                                }
                            }
                            catch
                            {
                                // Keep the live position.
                            }
                        }

                        if (Vector3.Distance(origin, position) > _maxRange &&
                            !_lockedIds.Contains(unit.GetInstanceID()))
                        {
                            continue;
                        }

                        Mark(unit, position, now);
                        if (marker.selected)
                        {
                            _lockedIds.Add(unit.GetInstanceID());
                        }
                    }
                }

                // Keep known contacts that are outside the base HUD marker
                // list (off-screen, map contacts, or marker suppression).
                if (hq != null)
                {
                    foreach (KeyValuePair<PersistentID, TrackingInfo> pair in
                             hq.trackingDatabase)
                    {
                        TrackingInfo info = pair.Value;
                        if (info == null)
                        {
                            continue;
                        }

                        Unit unit;
                        if (!info.TryGetUnit(out unit) ||
                            !IsValidUnit(localAircraft, unit))
                        {
                            continue;
                        }

                        int id = unit.GetInstanceID();
                        if (_seen.Contains(id))
                        {
                            continue;
                        }

                        bool friendly = IsFriendly(hq, localAircraft, unit);
                        if (friendly && !_includeFriendly)
                        {
                            continue;
                        }

                        Vector3 position = info.Observed()
                            ? unit.transform.position
                            : info.lastKnownPosition.AsVector3();
                        if (Vector3.Distance(origin, position) > _maxRange &&
                            !_lockedIds.Contains(id))
                        {
                            continue;
                        }

                        Mark(unit, position, now);
                    }
                }

                if (_includeFriendly && UnitRegistry.allUnits != null)
                {
                    List<Unit> all = UnitRegistry.allUnits;
                    for (int i = 0; i < all.Count; i++)
                    {
                        Unit unit = all[i];
                        if (!IsValidUnit(localAircraft, unit) ||
                            !IsFriendly(hq, localAircraft, unit))
                        {
                            continue;
                        }

                        int id = unit.GetInstanceID();
                        if (_seen.Contains(id))
                        {
                            continue;
                        }

                        Vector3 position = unit.transform.position;
                        if (Vector3.Distance(origin, position) > _maxRange)
                        {
                            continue;
                        }

                        Mark(unit, position, now);
                    }
                }

                Prune(hq, now);
                _lastError = string.Empty;
            }
            catch (Exception exception)
            {
                _lastError = exception.Message;
            }
        }

        private static List<HUDUnitMarker> GetMarkers()
        {
            if (MarkerListField == null)
            {
                return null;
            }

            try
            {
                CombatHUD hud = SceneSingleton<CombatHUD>.i;
                return hud != null
                    ? MarkerListField.GetValue(hud) as List<HUDUnitMarker>
                    : null;
            }
            catch
            {
                return null;
            }
        }

        private void Mark(Unit unit, Vector3 position, float now)
        {
            if (unit == null)
            {
                return;
            }

            int id = unit.GetInstanceID();
            Entry entry;
            if (!_entries.TryGetValue(id, out entry))
            {
                entry = new Entry
                {
                    Unit = unit
                };
                _entries.Add(id, entry);
            }

            entry.Unit = unit;
            entry.LastDetectedTime = now;
            entry.LastKnownPosition = position;
            _seen.Add(id);
        }

        private void Prune(FactionHQ hq, float now)
        {
            _removeIds.Clear();
            foreach (KeyValuePair<int, Entry> pair in _entries)
            {
                Entry entry = pair.Value;
                Unit unit = entry.Unit;
                if (unit == null || unit.disabled)
                {
                    _removeIds.Add(pair.Key);
                    continue;
                }

                float age = now - entry.LastDetectedTime;
                if (age > ContactHoldSeconds)
                {
                    _removeIds.Add(pair.Key);
                    continue;
                }

                if (_seen.Contains(pair.Key) || hq == null)
                {
                    continue;
                }

                try
                {
                    GlobalPosition known;
                    if (hq.TryGetKnownPosition(unit, out known))
                    {
                        entry.LastKnownPosition = known.AsVector3();
                    }
                }
                catch
                {
                    // Keep the cached position.
                }
            }

            for (int i = 0; i < _removeIds.Count; i++)
            {
                int id = _removeIds[i];
                _entries.Remove(id);
                _nameCache.Remove(id);
                _playerCache.Remove(id);
            }
        }

        private void RefreshNames()
        {
            if (_aircraft == null)
            {
                return;
            }

            foreach (KeyValuePair<int, Entry> pair in _entries)
            {
                Unit unit = pair.Value.Unit;
                if (unit == null || unit.disabled)
                {
                    continue;
                }

                int id = pair.Key;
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
            }
        }

        private void BuildContacts(Aircraft localAircraft)
        {
            _contacts.Clear();
            AirCount = 0;
            GroundCount = 0;
            FriendlyCount = 0;
            StaleCount = 0;

            FactionHQ hq = GetHq(localAircraft);
            float now = Time.unscaledTime;
            Vector3 origin = localAircraft.transform.position;
            foreach (KeyValuePair<int, Entry> pair in _entries)
            {
                Entry entry = pair.Value;
                Unit unit = entry.Unit;
                if (unit == null || unit.disabled)
                {
                    continue;
                }

                int id = pair.Key;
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
                float age = now - entry.LastDetectedTime;
                bool stale = age > ContactStaleSeconds;
                Vector3 position = stale
                    ? entry.LastKnownPosition
                    : unit.transform.position;
                float staleAlpha = stale
                    ? Mathf.Clamp(
                        1f - (age - ContactStaleSeconds) /
                        Mathf.Max(
                            0.01f,
                            ContactHoldSeconds - ContactStaleSeconds),
                        0.35f,
                        1f)
                    : 1f;
                bool friendly = IsFriendly(hq, localAircraft, unit);
                bool aircraft = unit is Aircraft;
                HudTargetContact contact = new HudTargetContact
                {
                    Id = id,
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
                    IsGround = !aircraft,
                    IsStale = stale,
                    StaleAlpha = staleAlpha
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

                if (stale)
                {
                    StaleCount++;
                }
            }

            _contacts.Sort(CompareContacts);
        }

        private static int CompareContacts(
            HudTargetContact a,
            HudTargetContact b)
        {
            int aPriority = a.IsLocked ? 0 : (a.IsStale ? 2 : 1);
            int bPriority = b.IsLocked ? 0 : (b.IsStale ? 2 : 1);
            if (aPriority != bPriority)
            {
                return aPriority.CompareTo(bPriority);
            }

            if (a.IsAircraft != b.IsAircraft)
            {
                return a.IsAircraft ? -1 : 1;
            }

            int range = a.Range.CompareTo(b.Range);
            if (range != 0)
            {
                return range;
            }

            return a.Id.CompareTo(b.Id);
        }

        private static FactionHQ GetHq(Aircraft localAircraft)
        {
            FactionHQ hq = localAircraft.MapHQ;
            if (hq == null &&
                localAircraft.HQ.Value != null)
            {
                hq = localAircraft.HQ.Value as FactionHQ;
            }

            return hq;
        }

        private static bool IsValidUnit(Aircraft localAircraft, Unit unit)
        {
            return unit != null &&
                   unit != localAircraft &&
                   !unit.disabled;
        }

        private static bool IsFriendly(
            FactionHQ hq,
            Aircraft localAircraft,
            Unit unit)
        {
            if (unit == null || localAircraft == null)
            {
                return false;
            }

            if (hq != null && unit.MapHQ != null)
            {
                return unit.MapHQ == hq;
            }

            return unit.NetworkHQ != null &&
                   unit.NetworkHQ == localAircraft.NetworkHQ;
        }
    }
}
