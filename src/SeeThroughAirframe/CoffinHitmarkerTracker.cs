using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal struct CoffinHitmark
    {
        public Vector3 WorldPosition;
        public float HitTime;
    }

    // Reads the base game's pooled CombatHUD hit markers. COFFIN hides the
    // stock icon layer, so this feeds a configurable COFFIN square instead
    // of reimplementing hit detection.
    internal sealed class CoffinHitmarkerTracker
    {
        private readonly List<CoffinHitmark> _hits =
            new List<CoffinHitmark>();
        private FieldInfo _listField;
        private FieldInfo _hitTimeField;
        private FieldInfo _hitUnitField;
        private FieldInfo _hitOffsetField;
        private string _lastError = string.Empty;

        public IReadOnlyList<CoffinHitmark> Hits => _hits;
        public int Count => _hits.Count;
        public string LastError => _lastError;

        public void Update(float duration)
        {
            _hits.Clear();
            try
            {
                CombatHUD hud = SceneSingleton<CombatHUD>.i;
                if (hud == null)
                {
                    _lastError = "no CombatHUD";
                    return;
                }

                EnsureFields(hud);
                if (_listField == null)
                {
                    _lastError = "hitMarkers field not found";
                    return;
                }

                IList markers = _listField.GetValue(hud) as IList;
                if (markers == null)
                {
                    _lastError = "hitMarkers list unavailable";
                    return;
                }

                float now = Time.timeSinceLevelLoad;
                float life = Mathf.Clamp(duration, 0.05f, 2f);
                for (int i = 0; i < markers.Count; i++)
                {
                    object marker = markers[i];
                    if (marker == null)
                    {
                        continue;
                    }

                    float hitTime = (float)_hitTimeField.GetValue(marker);
                    if (hitTime <= 0f || now - hitTime > life)
                    {
                        continue;
                    }

                    Unit unit = _hitUnitField.GetValue(marker) as Unit;
                    if (unit == null || unit.disabled)
                    {
                        continue;
                    }

                    Vector3 offset = (Vector3)_hitOffsetField.GetValue(marker);
                    _hits.Add(new CoffinHitmark
                    {
                        WorldPosition = unit.transform.position + offset,
                        HitTime = hitTime
                    });
                }

                _lastError = string.Empty;
            }
            catch (Exception exception)
            {
                _lastError = exception.Message;
            }
        }

        public void Reset()
        {
            _hits.Clear();
            _lastError = string.Empty;
        }

        private void EnsureFields(CombatHUD hud)
        {
            if (_listField != null)
            {
                return;
            }

            _listField = hud.GetType().GetField(
                "hitMarkers",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (_listField == null)
            {
                return;
            }

            Type markerType = _listField.FieldType.IsGenericType
                ? _listField.FieldType.GetGenericArguments()[0]
                : null;
            if (markerType == null)
            {
                _listField = null;
                return;
            }

            _hitTimeField = markerType.GetField(
                "hitTime",
                BindingFlags.Instance | BindingFlags.Public |
                BindingFlags.NonPublic);
            _hitUnitField = markerType.GetField(
                "hitUnit",
                BindingFlags.Instance | BindingFlags.Public |
                BindingFlags.NonPublic);
            _hitOffsetField = markerType.GetField(
                "hitOffset",
                BindingFlags.Instance | BindingFlags.Public |
                BindingFlags.NonPublic);
            if (_hitTimeField == null ||
                _hitUnitField == null ||
                _hitOffsetField == null)
            {
                _listField = null;
            }
        }
    }
}
