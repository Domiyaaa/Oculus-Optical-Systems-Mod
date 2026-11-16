using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal struct CoffinNotch
    {
        public Vector3 Direction;
        public Color Color;
        public string SeekerType;
        public float Distance;
    }

    // Mirrors the base ThreatItem notch calculation for ARH/SARH missiles.
    // COFFIN hides iconLayer, so this feeds a replacement diamond on the HUD
    // and a notch bar around the ODS compass ring.
    internal sealed class CoffinNotchTracker
    {
        private readonly List<CoffinNotch> _notches =
            new List<CoffinNotch>();
        private string _lastError = string.Empty;

        public IReadOnlyList<CoffinNotch> Notches => _notches;
        public int Count => _notches.Count;
        public string LastError => _lastError;

        public void Update(Aircraft aircraft)
        {
            _notches.Clear();
            if (aircraft == null)
            {
                return;
            }

            try
            {
                MissileWarning warning = aircraft.GetMissileWarningSystem();
                if (warning == null ||
                    warning.knownMissiles == null ||
                    warning.knownMissiles.Count == 0)
                {
                    _lastError = string.Empty;
                    return;
                }

                Vector3 velocity = aircraft.rb != null
                    ? aircraft.rb.velocity
                    : Vector3.zero;
                for (int i = 0; i < warning.knownMissiles.Count; i++)
                {
                    Missile missile = warning.knownMissiles[i];
                    if (missile == null || missile.disabled)
                    {
                        continue;
                    }

                    string seeker = missile.GetSeekerType();
                    if (seeker != "ARH" && seeker != "SARH")
                    {
                        continue;
                    }

                    Vector3 evasion =
                        missile.GetEvasionPoint() - aircraft.GlobalPosition();
                    Vector3 right = Vector3.Cross(evasion, velocity);
                    Vector3 direction = Vector3.Cross(evasion, right);
                    if (Vector3.Dot(
                            aircraft.transform.forward,
                            direction) < 0f)
                    {
                        direction *= -1f;
                    }

                    direction.y = 0f;
                    if (direction.sqrMagnitude < 1f)
                    {
                        continue;
                    }

                    Color color = Color.green;
                    if (missile.seekerMode ==
                        Missile.SeekerMode.activeLock)
                    {
                        color = Color.Lerp(
                            Color.yellow,
                            Color.red,
                            Mathf.Sin(
                                Time.timeSinceLevelLoad * 20f) + 0.5f);
                    }
                    else if (missile.seekerMode ==
                             Missile.SeekerMode.activeSearch)
                    {
                        color = Color.Lerp(
                            Color.green,
                            Color.yellow,
                            Mathf.Sin(
                                Time.timeSinceLevelLoad * 10f) + 0.5f);
                    }

                    _notches.Add(new CoffinNotch
                    {
                        Direction = direction.normalized,
                        Color = color,
                        SeekerType = seeker,
                        Distance = Vector3.Distance(
                            aircraft.transform.position,
                            missile.transform.position)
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
            _notches.Clear();
            _lastError = string.Empty;
        }
    }
}
