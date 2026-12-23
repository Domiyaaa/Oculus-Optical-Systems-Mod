using System;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal enum ExplosionSurface
    {
        Terrain,
        Armor,
        Water,
        Underwater,
        Air
    }

    internal enum ExplosionClass
    {
        Micro,
        Small,
        Medium,
        Large,
        Heavy,
        Strategic
    }

    internal enum ExplosionRole
    {
        Standard,
        Tank,
        Cookoff,
        CookoffFire,
        Strategic
    }

    // Yield/surface profile for the sensor-feed explosion overhaul.
    // This is intentionally a visual profile, not a damage model.
    internal sealed class ExplosionProfile
    {
        public ExplosionClass Class;
        public ExplosionSurface Surface;
        public float FireballRadius;
        public float FireballDuration;
        public float SmokeDuration;
        public float SmokeRadius;
        public float SmokeRise;
        public float DustDuration;
        public float DustRadius;
        public float DebrisDuration;
        public int DebrisCount;
        public float ShockDuration;
        public float ShockRadius;
        public float FlashDuration;
        public float FlashIntensity;
        public float ExposureEv;
        public float SmokeOpacityScale = 1f;
        public float DustOpacityScale = 1f;
        public bool Strategic;
        public bool Nuke;
        public bool NoLiveParticles;
        public bool NoDust;
        public bool NoFireball;
        public bool Water;
        public bool Underwater;

        public float MaxLifetime
        {
            get
            {
                return Mathf.Max(
                    Mathf.Max(FireballDuration, SmokeDuration),
                    Mathf.Max(DustDuration, 1f)) + 2f;
            }
        }

        public static ExplosionProfile For(
            float yieldKg,
            ExplosionSurface surface)
        {
            ExplosionClass yieldClass = ClassFor(YieldKg(yieldKg));
            ExplosionProfile profile = FromClass(yieldClass);
            profile.Surface = surface;

            switch (surface)
            {
                case ExplosionSurface.Water:
                    profile.Water = true;
                    profile.NoDust = true;
                    profile.NoFireball = true;
                    profile.FireballRadius *= 0.45f;
                    profile.SmokeRadius *= 0.9f;
                    profile.DebrisCount = 0;
                    profile.FlashIntensity *= 0.8f;
                    profile.ExposureEv *= 0.7f;
                    break;
                case ExplosionSurface.Underwater:
                    profile.Underwater = true;
                    profile.NoDust = true;
                    profile.NoFireball = true;
                    profile.SmokeRadius *= 0.6f;
                    profile.SmokeDuration *= 0.8f;
                    profile.DebrisCount = 0;
                    profile.FlashIntensity *= 0.35f;
                    profile.ExposureEv *= 0.45f;
                    break;
                case ExplosionSurface.Air:
                    profile.NoDust = true;
                    profile.FireballRadius *= 1.15f;
                    profile.SmokeRadius *= 1.2f;
                    profile.SmokeRise *= 1.25f;
                    break;
                case ExplosionSurface.Armor:
                    profile.FireballRadius *= 0.8f;
                    profile.DustRadius *= 0.55f;
                    profile.DebrisCount = Mathf.RoundToInt(
                        profile.DebrisCount * 1.35f);
                    break;
                case ExplosionSurface.Terrain:
                    profile.DustRadius *= 1.1f;
                    break;
            }

            return profile;
        }

        public static float YieldKg(float yieldKg)
        {
            return Mathf.Clamp(
                yieldKg,
                0.5f,
                250f * 1000f * 1000f);
        }

        public static ExplosionClass ClassFor(float yieldKg)
        {
            if (yieldKg <= 2f)
            {
                return ExplosionClass.Micro;
            }

            if (yieldKg <= 25f)
            {
                return ExplosionClass.Small;
            }

            if (yieldKg <= 250f)
            {
                return ExplosionClass.Medium;
            }

            if (yieldKg <= 2000f)
            {
                return ExplosionClass.Large;
            }

            if (yieldKg <= 20000f)
            {
                return ExplosionClass.Heavy;
            }

            return ExplosionClass.Strategic;
        }

        private static ExplosionProfile FromClass(
            ExplosionClass explosionClass)
        {
            switch (explosionClass)
            {
                case ExplosionClass.Micro:
                    return new ExplosionProfile
                    {
                        Class = explosionClass,
                        FireballRadius = 4f,
                        FireballDuration = 0.35f,
                        SmokeDuration = 6f,
                        SmokeRadius = 5f,
                        SmokeRise = 3f,
                        DustDuration = 3f,
                        DustRadius = 7f,
                        DebrisDuration = 3f,
                        DebrisCount = 8,
                        ShockDuration = 0.25f,
                        ShockRadius = 10f,
                        FlashDuration = 0.06f,
                        FlashIntensity = 0.55f,
                        ExposureEv = 0.7f,
                        SmokeOpacityScale = 0.50f,
                        DustOpacityScale = 0.45f
                    };
                case ExplosionClass.Small:
                    return new ExplosionProfile
                    {
                        Class = explosionClass,
                        FireballRadius = 7f,
                        FireballDuration = 0.6f,
                        SmokeDuration = 10f,
                        SmokeRadius = 9f,
                        SmokeRise = 6f,
                        DustDuration = 5f,
                        DustRadius = 12f,
                        DebrisDuration = 5f,
                        DebrisCount = 16,
                        ShockDuration = 0.45f,
                        ShockRadius = 20f,
                        FlashDuration = 0.09f,
                        FlashIntensity = 1f,
                        ExposureEv = 1.3f,
                        SmokeOpacityScale = 0.55f,
                        DustOpacityScale = 0.50f
                    };
                case ExplosionClass.Medium:
                    return new ExplosionProfile
                    {
                        Class = explosionClass,
                        FireballRadius = 15f,
                        FireballDuration = 1f,
                        SmokeDuration = 16f,
                        SmokeRadius = 18f,
                        SmokeRise = 14f,
                        DustDuration = 8f,
                        DustRadius = 24f,
                        DebrisDuration = 7f,
                        DebrisCount = 32,
                        ShockDuration = 0.8f,
                        ShockRadius = 40f,
                        FlashDuration = 0.14f,
                        FlashIntensity = 1.35f,
                        ExposureEv = 2.1f,
                        SmokeOpacityScale = 0.65f,
                        DustOpacityScale = 0.55f
                    };
                case ExplosionClass.Large:
                    return new ExplosionProfile
                    {
                        Class = explosionClass,
                        FireballRadius = 30f,
                        FireballDuration = 2f,
                        SmokeDuration = 24f,
                        SmokeRadius = 36f,
                        SmokeRise = 30f,
                        DustDuration = 12f,
                        DustRadius = 48f,
                        DebrisDuration = 10f,
                        DebrisCount = 60,
                        ShockDuration = 1.3f,
                        ShockRadius = 80f,
                        FlashDuration = 0.25f,
                        FlashIntensity = 1.7f,
                        ExposureEv = 3.1f,
                        SmokeOpacityScale = 0.70f,
                        DustOpacityScale = 0.60f
                    };
                case ExplosionClass.Heavy:
                    return new ExplosionProfile
                    {
                        Class = explosionClass,
                        FireballRadius = 65f,
                        FireballDuration = 4f,
                        SmokeDuration = 30f,
                        SmokeRadius = 72f,
                        SmokeRise = 65f,
                        DustDuration = 15f,
                        DustRadius = 100f,
                        DebrisDuration = 14f,
                        DebrisCount = 100,
                        ShockDuration = 2f,
                        ShockRadius = 170f,
                        FlashDuration = 0.42f,
                        FlashIntensity = 2.1f,
                        ExposureEv = 4f,
                        SmokeOpacityScale = 0.65f,
                        DustOpacityScale = 0.50f
                    };
                default:
                    return new ExplosionProfile
                    {
                        Class = ExplosionClass.Strategic,
                        FireballRadius = 140f,
                        FireballDuration = 8f,
                        SmokeDuration = 24f,
                        SmokeRadius = 160f,
                        SmokeRise = 180f,
                        DustDuration = 12f,
                        DustRadius = 240f,
                        DebrisDuration = 18f,
                        DebrisCount = 140,
                        ShockDuration = 3f,
                        ShockRadius = 380f,
                        FlashDuration = 0.75f,
                        FlashIntensity = 2.7f,
                        ExposureEv = 5f,
                        SmokeOpacityScale = 0.35f,
                        DustOpacityScale = 0.20f,
                        Strategic = true,
                        Nuke = true,
                        NoLiveParticles = true
                    };
            }
        }

        public static string ClassName(ExplosionClass value)
        {
            return value.ToString();
        }

        public static string SurfaceName(ExplosionSurface value)
        {
            return value.ToString();
        }

        public static string YieldLabel(float yieldKg)
        {
            if (yieldKg >= 1000000f)
            {
                return (yieldKg / 1000000f).ToString("0.##") + " kt";
            }

            if (yieldKg >= 1000f)
            {
                return (yieldKg / 1000f).ToString("0.##") + " t";
            }

            return yieldKg.ToString("0.##") + " kg";
        }

        public static string TestLabel(float yieldKg)
        {
            return "Cauliflower Explosion Test " + YieldLabel(yieldKg);
        }

        public static ExplosionClass ParseClassName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return ExplosionClass.Small;
            }

            if (Enum.TryParse(name, true, out ExplosionClass value))
            {
                return value;
            }

            return ExplosionClass.Small;
        }
    }
}
