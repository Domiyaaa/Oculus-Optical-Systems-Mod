using UnityEngine;

namespace SeeThroughAirframe
{
    internal sealed class CoffinEnvelopeSettings
    {
        public bool ShowNez = true;
        public bool ShowShoot = true;
        public float NezFraction = 0.45f;
        public float MaxRangeMultiplier = 1f;
        public float MinRangeMeters = 300f;
        public float TapeHeight = 150f;
        public float TapeWidth = 76f;
        public Color NezColor = new Color(0.35f, 1f, 0.52f, 1f);
        public Color ShootColor = new Color(1f, 0.82f, 0.22f, 1f);
        public float ShootFlashRate = 6f;
        public float GunShootAngle = 6f;
        public string ShootText = "SHOOT";
    }

    internal static class CoffinWeaponEnvelope
    {
        public static bool CanEngage(
            WeaponInfo info,
            CoffinTargetContact target)
        {
            if (info == null || target == null)
            {
                return false;
            }

            if (info.gun)
            {
                return true;
            }

            // Bombs and glide bombs use the game's release cues, not a SHOOT
            // or NEZ envelope.
            if (info.bomb || info.glideBomb)
            {
                return false;
            }

            if (!info.missile && !info.energy)
            {
                return false;
            }

            if (target.IsAircraft)
            {
                return info.effectiveness.antiAir > 0.01f ||
                       info.effectiveness.antiMissile > 0.01f;
            }

            return info.effectiveness.antiSurface > 0.01f ||
                   info.effectiveness.antiRadar > 0.01f;
        }

        public static void Compute(
            Aircraft aircraft,
            WeaponStation station,
            CoffinTargetContact target,
            CoffinEnvelopeSettings settings,
            out float minRange,
            out float nezRange,
            out float maxRange,
            out bool inRange,
            out bool inNez)
        {
            minRange = 0f;
            nezRange = 0f;
            maxRange = 0f;
            inRange = false;
            inNez = false;
            if (aircraft == null || station == null || target == null)
            {
                return;
            }

            WeaponInfo info = station.WeaponInfo;
            if (!CanEngage(info, target))
            {
                return;
            }

            float targetRange = target.Range;
            float alt = Mathf.Max(0f, aircraft.transform.position.y -
                                    target.Position.y);
            float speed = Mathf.Max(1f, aircraft.speed);
            float targetSpeed = target.Unit != null
                ? Mathf.Max(0f, target.Unit.speed)
                : 0f;
            float configuredMin = settings != null
                ? Mathf.Max(0f, settings.MinRangeMeters)
                : 0f;
            float fraction = settings != null
                ? Mathf.Clamp(settings.NezFraction, 0.1f, 0.95f)
                : 0.45f;

            if (info == null)
            {
                maxRange = 2000f;
                minRange = configuredMin;
                nezRange = Mathf.Lerp(minRange, maxRange, fraction);
            }
            else if (info.gun)
            {
                float gunRange = info.targetRequirements.maxRange;
                if (gunRange > 0.1f)
                {
                    maxRange = gunRange * 0.75f;
                }
                else
                {
                    maxRange = Mathf.Min(
                        Mathf.Max(500f, info.muzzleVelocity * 1.4f),
                        5000f) * 0.75f;
                }

                minRange = Mathf.Min(
                    Mathf.Max(configuredMin, maxRange * 0.05f),
                    maxRange * 0.85f);
                nezRange = Mathf.Lerp(minRange, maxRange, fraction);
            }
            else if (info.bomb || info.glideBomb)
            {
                float gravity = Mathf.Max(
                    1f,
                    info.gravMult * 9.81f);
                float tof = Mathf.Sqrt(
                    Mathf.Max(0.1f, 2f * alt / gravity));
                maxRange = Mathf.Max(
                    200f,
                    speed * tof *
                    (info.glideBomb ? 3f : 1.15f));
                minRange = Mathf.Min(
                    Mathf.Max(configuredMin, maxRange * 0.05f),
                    maxRange * 0.85f);
                nezRange = Mathf.Lerp(minRange, maxRange, fraction);
            }
            else
            {
                // Use the same missile data and kinematic calculation as
                // the game HUD: TargetRequirements for the nominal envelope
                // and Missile.CalcRange for the current target's actual max
                // range and no-escape range.
                float requiredMin = info.targetRequirements.minRange;
                float requiredMax = info.targetRequirements.maxRange;
                float calculatedMax = 0f;
                float calculatedNez = 0f;
                Missile prefab = info.weaponPrefab != null
                    ? info.weaponPrefab.GetComponent<Missile>()
                    : null;
                if (prefab != null)
                {
                    calculatedMax = prefab.CalcRange(
                        speed,
                        aircraft.transform.position.y,
                        target.Position.y,
                        targetRange,
                        targetSpeed,
                        out calculatedNez);
                }

                if (calculatedMax > 0.1f)
                {
                    maxRange = calculatedMax;
                }
                else if (requiredMax > 0.1f)
                {
                    maxRange = requiredMax;
                }
                else
                {
                    maxRange = Mathf.Max(
                        500f,
                        info.maxSpeed * 8f);
                }

                minRange = requiredMin > 0.1f
                    ? requiredMin
                    : configuredMin;
                if (calculatedNez > 0.1f)
                {
                    nezRange = calculatedNez;
                }
                else if (requiredMin > 0.1f && requiredMax > 0.1f)
                {
                    nezRange = Mathf.Lerp(
                        requiredMin,
                        requiredMax,
                        fraction);
                }
                else
                {
                    nezRange = Mathf.Lerp(
                        minRange,
                        maxRange,
                        fraction);
                }
            }

            float multiplier = Mathf.Clamp(
                settings != null ? settings.MaxRangeMultiplier : 1f,
                0.1f,
                5f);
            maxRange *= multiplier;
            nezRange *= multiplier;
            minRange *= multiplier;
            minRange = Mathf.Clamp(
                minRange,
                0f,
                Mathf.Max(0f, maxRange * 0.85f));
            nezRange = Mathf.Clamp(nezRange, minRange, maxRange);
            inRange = targetRange >= minRange &&
                      targetRange <= maxRange;
            inNez = targetRange >= nezRange &&
                    targetRange <= maxRange;
            if (inRange && info.gun)
            {
                inRange = GunAimAligned(
                    aircraft,
                    station,
                    target,
                    settings);
                if (!inRange)
                {
                    inNez = false;
                }
            }
        }

        private static bool GunAimAligned(
            Aircraft aircraft,
            WeaponStation station,
            CoffinTargetContact target,
            CoffinEnvelopeSettings settings)
        {
            Vector3 aimPosition = target.Position;
            try
            {
                ControlsFilter filter = aircraft.GetControlsFilter();
                if (filter != null)
                {
                    GlobalPosition? aimPoint;
                    GlobalPosition? impactPoint;
                    filter.GetAim(
                        target.Unit,
                        out aimPoint,
                        out impactPoint);
                    if (aimPoint.HasValue)
                    {
                        aimPosition = aimPoint.Value.ToLocalPosition();
                    }
                }
            }
            catch
            {
                aimPosition = target.Position;
            }

            Vector3 toAim = aimPosition - aircraft.transform.position;
            if (toAim.sqrMagnitude < 1f)
            {
                return false;
            }

            float angle = Vector3.Angle(
                GetGunForward(aircraft, station),
                toAim);
            float limit = settings != null
                ? Mathf.Clamp(settings.GunShootAngle, 1f, 30f)
                : 6f;
            return angle <= limit;
        }

        public static Vector3 GetGunForward(
            Aircraft aircraft,
            WeaponStation station)
        {
            Vector3 forward = aircraft.transform.forward;
            try
            {
                if (station.Weapons == null ||
                    station.Weapons.Count == 0)
                {
                    return forward;
                }

                Vector3 sum = Vector3.zero;
                for (int i = 0; i < station.Weapons.Count; i++)
                {
                    Weapon weapon = station.Weapons[i];
                    if (weapon != null && weapon.transform != null)
                    {
                        sum += weapon.transform.forward;
                    }
                }

                if (sum.sqrMagnitude > 0.01f)
                {
                    forward = sum.normalized;
                }
            }
            catch
            {
                forward = aircraft.transform.forward;
            }

            return forward;
        }
    }
}
