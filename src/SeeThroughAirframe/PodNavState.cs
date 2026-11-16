using System.Reflection;
using System.Collections.Generic;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class PodNavState
    {
        public bool HasWaypoint;
        public Vector3 WaypointPosition;
        public string WaypointLabel = "WPT";
        public float WaypointRange;
        public float WaypointBearing;
        public float WaypointTime;

        private ObjectiveMarkerManager _markerManager;
        private DynamicMap _map;
        private MethodInfo _getPositionsMethod;
        private float _nextScan;
        private float _scanRange = 60000f;

        public void Reset()
        {
            HasWaypoint = false;
            WaypointPosition = Vector3.zero;
            WaypointLabel = "WPT";
            WaypointRange = 0f;
            WaypointBearing = 0f;
            WaypointTime = 0f;
            _nextScan = 0f;
        }

        public void Update(
            Aircraft aircraft,
            float rangeMeters,
            float deltaTime)
        {
            if (aircraft == null)
            {
                HasWaypoint = false;
                return;
            }

            _scanRange = Mathf.Max(1000f, rangeMeters);
            _nextScan -= deltaTime;
            if (_nextScan > 0f)
            {
                UpdateBearing(aircraft);
                return;
            }

            _nextScan = 0.75f;
            if (_markerManager == null)
            {
                _markerManager =
                    Object.FindObjectOfType<ObjectiveMarkerManager>();
                _getPositionsMethod = null;
            }

            if (_markerManager != null && _getPositionsMethod == null)
            {
                _getPositionsMethod = typeof(ObjectiveMarkerManager)
                    .GetMethod(
                        "GetAllPositions",
                        BindingFlags.Instance |
                        BindingFlags.NonPublic |
                        BindingFlags.Public);
            }

            Vector3 origin = aircraft.transform.position;
            bool found = false;
            Vector3 best = Vector3.zero;
            string bestLabel = "WPT";
            float bestDistance = float.PositiveInfinity;

            if (_markerManager != null && _getPositionsMethod != null)
            {
                List<MissionPosition.PositionResult> positions = null;
                try
                {
                    positions = _getPositionsMethod.Invoke(
                        _markerManager,
                        null) as List<MissionPosition.PositionResult>;
                }
                catch
                {
                    positions = null;
                }

                if (positions != null)
                {
                    for (int i = 0; i < positions.Count; i++)
                    {
                        MissionPosition.PositionResult position =
                            positions[i];
                        if (position.Objective != null &&
                            position.Objective.Status !=
                            NuclearOption.SavedMission.ObjectiveStatus.Running)
                        {
                            continue;
                        }

                        Vector3 candidate = position.Position.AsVector3();
                        float distance = Vector3.Distance(origin, candidate);
                        if (distance < 50f || distance > _scanRange)
                        {
                            continue;
                        }

                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            best = candidate;
                            bestLabel = GetObjectiveLabel(position.Objective);
                            found = true;
                        }
                    }
                }
            }

            if (!found)
            {
                if (_map == null)
                {
                    DynamicMap[] maps = Object.FindObjectsOfType<DynamicMap>();
                    for (int i = 0; i < maps.Length; i++)
                    {
                        if (maps[i] != null &&
                            maps[i].HQ == aircraft.NetworkHQ)
                        {
                            _map = maps[i];
                            break;
                        }
                    }

                    if (_map == null && maps.Length > 0)
                    {
                        _map = maps[0];
                    }
                }

                if (_map != null && _map.waypoints != null)
                {
                    for (int i = 0; i < _map.waypoints.Count; i++)
                    {
                        MapWaypoint waypoint = _map.waypoints[i];
                        if (waypoint == null)
                        {
                            continue;
                        }

                        Vector3 candidate = waypoint.waypointPosition;
                        float distance = Vector3.Distance(origin, candidate);
                        if (distance < 50f || distance > _scanRange)
                        {
                            continue;
                        }

                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            best = candidate;
                            bestLabel = "WPT";
                            found = true;
                        }
                    }
                }
            }

            HasWaypoint = found;
            if (found)
            {
                WaypointPosition = best;
                WaypointLabel = bestLabel;
                WaypointRange = bestDistance;
            }
            else
            {
                WaypointPosition = Vector3.zero;
                WaypointLabel = "WPT";
                WaypointRange = 0f;
                WaypointBearing = 0f;
                WaypointTime = 0f;
            }

            UpdateBearing(aircraft);
        }

        private static string GetObjectiveLabel(
            NuclearOption.SavedMission.Objective objective)
        {
            if (objective != null &&
                objective.SavedObjective != null &&
                !string.IsNullOrEmpty(
                    objective.SavedObjective.DisplayName))
            {
                return objective.SavedObjective.DisplayName;
            }

            return "WPT";
        }

        private void UpdateBearing(Aircraft aircraft)
        {
            if (!HasWaypoint || aircraft == null)
            {
                return;
            }

            Vector3 delta = WaypointPosition - aircraft.transform.position;
            WaypointRange = delta.magnitude;
            WaypointBearing = Mathf.Repeat(
                Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg,
                360f);
            WaypointTime = WaypointRange / Mathf.Max(aircraft.speed, 1f);
        }
    }
}
