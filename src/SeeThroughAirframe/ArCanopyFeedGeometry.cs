using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SeeThroughAirframe
{
    // Measures the rendered cockpit so the AR Canopy feed surface can sit
    // just beyond the interior. This is geometry-only; it does not hide or
    // modify any cockpit renderer.
    internal static class ArCanopyFeedGeometry
    {
        private static readonly FieldInfo AircraftCockpitRenderersField =
            typeof(Aircraft).GetField(
                "cockpitRenderers",
                BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo CanopyGlassRenderersField =
            typeof(Canopy).GetField(
                "glassRenderers",
                BindingFlags.Instance | BindingFlags.NonPublic);

        public static void CollectCockpitRenderers(
            Aircraft aircraft,
            List<Renderer> output)
        {
            output.Clear();
            if (aircraft == null)
            {
                return;
            }

            HashSet<Renderer> seen = new HashSet<Renderer>();
            Renderer[] cockpit = AircraftCockpitRenderersField != null
                ? AircraftCockpitRenderersField.GetValue(aircraft)
                    as Renderer[]
                : null;
            if (cockpit != null)
            {
                for (int i = 0; i < cockpit.Length; i++)
                {
                    Renderer renderer = cockpit[i];
                    if (renderer != null && seen.Add(renderer))
                    {
                        output.Add(renderer);
                    }
                }
            }

            AddRenderers(
                aircraft.cockpit != null
                    ? aircraft.cockpit.transform
                    : null,
                seen,
                output);
            AddRenderers(
                aircraft.cockpitViewPoint,
                seen,
                output);

            Canopy[] canopies =
                aircraft.GetComponentsInChildren<Canopy>(true);
            for (int c = 0; c < canopies.Length; c++)
            {
                Canopy canopy = canopies[c];
                if (canopy == null)
                {
                    continue;
                }

                Renderer[] glass = CanopyGlassRenderersField != null
                    ? CanopyGlassRenderersField.GetValue(canopy)
                        as Renderer[]
                    : null;
                if (glass == null)
                {
                    continue;
                }

                for (int i = 0; i < glass.Length; i++)
                {
                    Renderer renderer = glass[i];
                    if (renderer != null && seen.Add(renderer))
                    {
                        output.Add(renderer);
                    }
                }
            }
        }

        public static void CollectCanopyGlassRenderers(
            Aircraft aircraft,
            List<Renderer> output)
        {
            output.Clear();
            if (aircraft == null)
            {
                return;
            }

            HashSet<Renderer> seen = new HashSet<Renderer>();
            Canopy[] canopies =
                aircraft.GetComponentsInChildren<Canopy>(true);
            for (int c = 0; c < canopies.Length; c++)
            {
                Canopy canopy = canopies[c];
                if (canopy == null)
                {
                    continue;
                }

                Renderer[] glass = CanopyGlassRenderersField != null
                    ? CanopyGlassRenderersField.GetValue(canopy)
                        as Renderer[]
                    : null;
                if (glass == null)
                {
                    continue;
                }

                for (int i = 0; i < glass.Length; i++)
                {
                    Renderer renderer = glass[i];
                    if (renderer != null && seen.Add(renderer))
                    {
                        output.Add(renderer);
                    }
                }
            }

            if (output.Count == 0)
            {
                CollectCockpitGlassRenderers(
                    aircraft,
                    output,
                    seen);
            }
        }

        public static void CollectCanopyInteriorRenderers(
            Aircraft aircraft,
            List<Renderer> output)
        {
            output.Clear();
            if (aircraft == null)
            {
                return;
            }

            List<Renderer> all = new List<Renderer>();
            if (aircraft.cockpit != null)
            {
                all.AddRange(
                    aircraft.cockpit.GetComponentsInChildren<Renderer>(
                        true));
            }

            if (aircraft.cockpitViewPoint != null)
            {
                all.AddRange(
                    aircraft.cockpitViewPoint.GetComponentsInChildren<Renderer>(
                        true));
            }

            if (all.Count == 0)
            {
                all.AddRange(
                    aircraft.GetComponentsInChildren<Renderer>(true));
            }

            HashSet<Renderer> seen = new HashSet<Renderer>();
            for (int i = 0; i < all.Count; i++)
            {
                Renderer renderer = all[i];
                if (renderer == null)
                {
                    continue;
                }

                string name = (renderer.name ?? string.Empty)
                    .ToLowerInvariant();
                Material material = renderer.sharedMaterial;
                string shader = material != null &&
                                material.shader != null
                    ? material.shader.name.ToLowerInvariant()
                    : string.Empty;
                bool isInterior =
                    (name.Contains("canopyglass") &&
                     name.Contains("interior")) ||
                    shader.Contains("canopy_int");
                if (isInterior && seen.Add(renderer))
                {
                    output.Add(renderer);
                }
            }
        }

        private static void CollectCockpitGlassRenderers(
            Aircraft aircraft,
            List<Renderer> output,
            HashSet<Renderer> seen)
        {
            List<Renderer> all = new List<Renderer>();
            if (aircraft.cockpit != null)
            {
                all.AddRange(
                    aircraft.cockpit.GetComponentsInChildren<Renderer>(
                        true));
            }

            if (aircraft.cockpitViewPoint != null)
            {
                all.AddRange(
                    aircraft.cockpitViewPoint.GetComponentsInChildren<Renderer>(
                        true));
            }

            if (all.Count == 0)
            {
                all.AddRange(
                    aircraft.GetComponentsInChildren<Renderer>(true));
            }

            List<Renderer> exterior = new List<Renderer>();
            for (int i = 0; i < all.Count; i++)
            {
                Renderer renderer = all[i];
                if (renderer == null)
                {
                    continue;
                }

                string name = (renderer.name ?? string.Empty)
                    .ToLowerInvariant();
                Material material = renderer.sharedMaterial;
                string shader = material != null &&
                                material.shader != null
                    ? material.shader.name.ToLowerInvariant()
                    : string.Empty;
                bool isCanopy =
                    name.Contains("canopy") ||
                    shader.Contains("canopy_int") ||
                    shader.Contains("glass");
                bool isFrame = name.Contains("frame");
                bool isInterior =
                    name.Contains("interior") ||
                    shader.Contains("canopy_int");
                if (isCanopy && !isFrame && !isInterior)
                {
                    exterior.Add(renderer);
                }
            }

            for (int i = 0; i < exterior.Count; i++)
            {
                Renderer renderer = exterior[i];
                if (renderer != null && seen.Add(renderer))
                {
                    output.Add(renderer);
                }
            }
        }

        private static void AddRenderers(
            Transform root,
            HashSet<Renderer> seen,
            List<Renderer> output)
        {
            if (root == null)
            {
                return;
            }

            Renderer[] renderers =
                root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer != null && seen.Add(renderer))
                {
                    output.Add(renderer);
                }
            }
        }
    }
}
