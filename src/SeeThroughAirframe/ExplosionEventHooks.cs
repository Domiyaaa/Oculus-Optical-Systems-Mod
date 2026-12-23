using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal static class ExplosionEventHooks
    {
        public static readonly Queue<ExplosionEvent> Pending =
            new Queue<ExplosionEvent>();

        public static bool Installed;
        public static bool Enabled;
        public static string LastError = "none";
        private const int MaxPending = 64;

        public static void Install(Action<string> log)
        {
            if (Installed)
            {
                return;
            }

            try
            {
                Harmony harmony = new Harmony(
                    "HMDFLIROverlay.CauliflowerExplosions");
                harmony.PatchAll(typeof(WarheadDetonatePatch));
                harmony.PatchAll(typeof(ShockwaveSetOwnerPatch));
                harmony.PatchAll(typeof(ExplosionAudioStartPatch));
                Installed = true;
                LastError = "none";
                log?.Invoke(
                    "Explosion event hooks installed (Harmony).");
            }
            catch (Exception exception)
            {
                Installed = false;
                LastError = exception.Message;
                log?.Invoke(
                    "Explosion Harmony hooks unavailable; using fallback scan: " +
                    exception.Message);
            }
        }

        public static void Queue(
            float yieldKg,
            Vector3 position,
            Vector3 normal,
            ExplosionSurface surface,
            string source,
            Transform root)
        {
            if (!Enabled || Pending.Count >= MaxPending)
            {
                return;
            }

            Pending.Enqueue(new ExplosionEvent
            {
                Time = Time.time,
                YieldKg = Mathf.Max(0.1f, yieldKg),
                Position = position,
                Normal = normal,
                Surface = surface,
                Source = source,
                Root = root
            });
        }

        public static ExplosionSurface InferSurface(Vector3 position)
        {
            if (position.y < Datum.LocalSeaY - 0.2f)
            {
                return ExplosionSurface.Underwater;
            }

            if (position.y < Datum.LocalSeaY + 1.5f)
            {
                return ExplosionSurface.Water;
            }

            RaycastHit hit;
            if (Physics.Raycast(
                    position + Vector3.up * 2f,
                    Vector3.down,
                    out hit,
                    250f,
                    ~0,
                    QueryTriggerInteraction.Ignore))
            {
                return hit.point.y < Datum.LocalSeaY + 0.5f
                    ? ExplosionSurface.Water
                    : ExplosionSurface.Terrain;
            }

            return ExplosionSurface.Air;
        }
    }

    [HarmonyPatch(typeof(Missile.Warhead), nameof(Missile.Warhead.Detonate))]
    internal static class WarheadDetonatePatch
    {
        private static void Postfix(
            Vector3 position,
            Vector3 normal,
            bool armed,
            float blastYield,
            bool hitArmor,
            bool hitTerrain)
        {
            if (!ExplosionEventHooks.Enabled || !armed)
            {
                return;
            }

            ExplosionSurface surface = hitArmor
                ? ExplosionSurface.Armor
                : hitTerrain
                    ? ExplosionSurface.Terrain
                    : ExplosionEventHooks.InferSurface(position);
            ExplosionEventHooks.Queue(
                Mathf.Max(0.1f, blastYield),
                position,
                normal,
                surface,
                "Warhead:" + (hitArmor
                    ? "armor"
                    : hitTerrain
                        ? "terrain"
                        : "air"),
                null);
        }
    }

    [HarmonyPatch(typeof(Shockwave), nameof(Shockwave.SetOwner))]
    internal static class ShockwaveSetOwnerPatch
    {
        private static readonly FieldInfo YieldField =
            typeof(Shockwave).GetField(
                "yieldKilotons",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private static void Postfix(
            Shockwave __instance,
            [HarmonyArgument(1)] float yield)
        {
            if (!ExplosionEventHooks.Enabled)
            {
                return;
            }

            if (__instance == null ||
                __instance.transform == null)
            {
                return;
            }

            // The warhead hook normally registers this first. This hook
            // catches fuel tanks, ammo cookoff, and other direct Shockwave
            // spawns. It also refreshes the yield when SetOwner is called
            // after Start.
            ExplosionEventHooks.Queue(
                Mathf.Max(0.1f, yield * 1000000f),
                __instance.transform.position,
                Vector3.up,
                ExplosionEventHooks.InferSurface(
                    __instance.transform.position),
                "Shockwave:" + __instance.name,
                __instance.transform);
        }
    }

    [HarmonyPatch(typeof(ExplosionAudio), "Start")]
    internal static class ExplosionAudioStartPatch
    {
        private static readonly FieldInfo SoundsField =
            typeof(ExplosionAudio).GetField(
                "explosionSounds",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo SoundYieldField =
            typeof(ExplosionAudio.ExplosionSound).GetField(
                "yield",
                BindingFlags.Instance | BindingFlags.Public);

        private static void Postfix(ExplosionAudio __instance)
        {
            if (!ExplosionEventHooks.Enabled)
            {
                return;
            }

            if (__instance == null ||
                __instance.transform == null)
            {
                return;
            }

            float yieldKg = 10f;
            try
            {
                Array sounds = SoundsField != null
                    ? SoundsField.GetValue(__instance) as Array
                    : null;
                if (sounds != null && sounds.Length > 0)
                {
                    float maxYield = 0f;
                    for (int i = 0; i < sounds.Length; i++)
                    {
                        object sound = sounds.GetValue(i);
                        object value = SoundYieldField != null
                            ? SoundYieldField.GetValue(sound)
                            : null;
                        if (value is float yield)
                        {
                            maxYield = Mathf.Max(maxYield, yield);
                        }
                    }

                    if (maxYield > 0f)
                    {
                        yieldKg = Mathf.Max(0.1f, maxYield);
                    }
                }
            }
            catch
            {
            }

            ExplosionEventHooks.Queue(
                yieldKg,
                __instance.transform.position,
                Vector3.up,
                ExplosionEventHooks.InferSurface(
                    __instance.transform.position),
                "ExplosionAudio:" + __instance.name,
                __instance.transform);
        }
    }
}
