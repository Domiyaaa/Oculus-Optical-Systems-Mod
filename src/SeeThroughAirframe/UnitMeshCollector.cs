using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeeThroughAirframe
{
    internal struct UnitMeshStats
    {
        public int PartCount;
        public int ExternalPartCount;
        public int HierarchyRenderers;
        public int UniqueRenderers;
        public int SkippedType;
        public int SkippedShadow;
        public int SkippedLayer;
        public int SkippedCameraLayer;
        public int SkippedCollisionProxy;
        public int SkippedDuplicate;
        public int SkippedOtherUnit;
        public int SkippedHull;
        public int Capped;
    }

    internal static class UnitMeshCollector
    {
        // Main-thread scratch list. CollectAndAppend is only called from the
        // mask renderers during their rebuild pass.
        private static readonly List<Material> MaterialScratch =
            new List<Material>(8);

        public static void CollectAndAppend(
            Unit unit,
            List<Renderer> renderers,
            HashSet<Renderer> seen,
            List<int> unitIndices,
            int unitIndex,
            int maxRenderers,
            int cameraCullingMask,
            out UnitMeshStats stats,
            bool hullOnly = false)
        {
            stats = new UnitMeshStats();
            if (unit == null || renderers == null || seen == null)
            {
                return;
            }

            int startCount = renderers.Count;
            AddHierarchy(
                unit,
                unit.transform,
                renderers,
                seen,
                unitIndices,
                unitIndex,
                maxRenderers,
                cameraCullingMask,
                hullOnly,
                ref stats);

            List<UnitPart> parts = unit.GetAllParts();
            if (parts != null)
            {
                stats.PartCount = parts.Count;
                for (int i = 0; i < parts.Count; i++)
                {
                    UnitPart part = parts[i];
                    if (part == null || part.transform == null)
                    {
                        continue;
                    }

                    if (part.transform == unit.transform ||
                        part.transform.IsChildOf(unit.transform))
                    {
                        continue;
                    }

                    stats.ExternalPartCount++;
                    AddHierarchy(
                        unit,
                        part.transform,
                        renderers,
                        seen,
                        unitIndices,
                        unitIndex,
                        maxRenderers,
                        cameraCullingMask,
                        hullOnly,
                        ref stats);
                }
            }

            DedupeUnitRange(
                renderers,
                unitIndices,
                startCount,
                ref stats);
            stats.UniqueRenderers = renderers.Count - startCount;
        }

        private static void AddHierarchy(
            Unit owner,
            Transform root,
            List<Renderer> renderers,
            HashSet<Renderer> seen,
            List<int> unitIndices,
            int unitIndex,
            int maxRenderers,
            int cameraCullingMask,
            bool hullOnly,
            ref UnitMeshStats stats)
        {
            if (root == null)
            {
                return;
            }

            Renderer[] found = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < found.Length; i++)
            {
                Renderer renderer = found[i];
                stats.HierarchyRenderers++;
                if (renderer == null)
                {
                    continue;
                }

                if (!(renderer is MeshRenderer) &&
                    !(renderer is SkinnedMeshRenderer))
                {
                    stats.SkippedType++;
                    continue;
                }

                if (renderer.shadowCastingMode ==
                    ShadowCastingMode.ShadowsOnly)
                {
                    stats.SkippedShadow++;
                    continue;
                }

                if (IsCollisionProxy(renderer.gameObject.name))
                {
                    stats.SkippedCollisionProxy++;
                    continue;
                }

                if (hullOnly && !IsHullRenderer(renderer, owner))
                {
                    stats.SkippedHull++;
                    continue;
                }

                int layer = renderer.gameObject.layer;
                if (IsExcludedLayer(layer))
                {
                    stats.SkippedLayer++;
                    continue;
                }

                if (cameraCullingMask != 0 &&
                    (cameraCullingMask & (1 << layer)) == 0)
                {
                    stats.SkippedCameraLayer++;
                    continue;
                }

                Unit rendererUnit =
                    renderer.GetComponentInParent<Unit>();
                if (rendererUnit != null && rendererUnit != owner)
                {
                    stats.SkippedOtherUnit++;
                    continue;
                }

                if (!seen.Add(renderer))
                {
                    continue;
                }

                if (renderers.Count >= maxRenderers)
                {
                    stats.Capped++;
                    continue;
                }

                renderers.Add(renderer);
                if (unitIndices != null)
                {
                    unitIndices.Add(unitIndex);
                }
            }
        }

        private static void DedupeUnitRange(
            List<Renderer> renderers,
            List<int> unitIndices,
            int start,
            ref UnitMeshStats stats)
        {
            int end = renderers.Count;
            if (end - start <= 1)
            {
                return;
            }

            Dictionary<string, int> best =
                new Dictionary<string, int>(end - start);
            for (int i = start; i < end; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                string key = BuildDedupeKey(renderer);
                int bestIndex;
                if (!best.TryGetValue(key, out bestIndex) ||
                    renderer.gameObject.layer >
                    renderers[bestIndex].gameObject.layer)
                {
                    best[key] = i;
                }
            }

            int write = start;
            for (int read = start; read < end; read++)
            {
                Renderer renderer = renderers[read];
                if (renderer == null)
                {
                    continue;
                }

                int bestIndex;
                if (!best.TryGetValue(BuildDedupeKey(renderer), out bestIndex) ||
                    bestIndex != read)
                {
                    stats.SkippedDuplicate++;
                    continue;
                }

                if (write != read)
                {
                    renderers[write] = renderers[read];
                    if (unitIndices != null &&
                        read < unitIndices.Count &&
                        write < unitIndices.Count)
                    {
                        unitIndices[write] = unitIndices[read];
                    }
                }

                write++;
            }

            if (write < end)
            {
                renderers.RemoveRange(write, end - write);
                if (unitIndices != null && write < unitIndices.Count)
                {
                    int removeCount = Mathf.Min(
                        unitIndices.Count - write,
                        end - write);
                    if (removeCount > 0)
                    {
                        unitIndices.RemoveRange(write, removeCount);
                    }
                }
            }
        }

        private static string BuildDedupeKey(Renderer renderer)
        {
            Vector3 position = renderer.transform.position;
            return renderer.gameObject.name +
                   "|" + Mathf.RoundToInt(position.x * 20f) +
                   "|" + Mathf.RoundToInt(position.y * 20f) +
                   "|" + Mathf.RoundToInt(position.z * 20f);
        }

        private static bool IsHullRenderer(
            Renderer renderer,
            Unit owner)
        {
            if (renderer == null)
            {
                return false;
            }

            LODGroup lodGroup =
                renderer.GetComponentInParent<LODGroup>();
            if (lodGroup != null)
            {
                LOD[] lods = lodGroup.GetLODs();
                if (lods != null && lods.Length > 0)
                {
                    if (owner is Building)
                    {
                        // Buildings: use the coarsest closed LOD so floors,
                        // walls, and interior trim do not create a
                        // floor-plan maze in the silhouette.
                        bool inCoarsest = false;
                        for (int lodIndex = lods.Length - 1;
                             lodIndex >= 0;
                             lodIndex--)
                        {
                            Renderer[] candidates =
                                lods[lodIndex].renderers;
                            if (candidates == null ||
                                candidates.Length == 0)
                            {
                                continue;
                            }

                            for (int i = 0; i < candidates.Length; i++)
                            {
                                if (candidates[i] == renderer)
                                {
                                    inCoarsest = true;
                                    break;
                                }
                            }

                            break;
                        }

                        if (!inCoarsest)
                        {
                            return false;
                        }
                    }
                    // Aircraft/ground/ships: keep all LOD renderers in the
                    // list and let the renderer's enabled flag select the
                    // active LOD at draw time. This avoids dropping the
                    // mask during LOD crossfades.
                }
            }

            // Conservative exterior filter for the contour/thermal masks.
            // The mask depth prepass already rejects hidden interior
            // geometry; this only catches explicitly named internal
            // containers. Visible bay doors, gear doors, cockpits,
            // nozzles, and hatches are kept.
            if (IsInteriorPartName(renderer.gameObject.name))
            {
                return false;
            }

            MaterialScratch.Clear();
            renderer.GetSharedMaterials(MaterialScratch);
            for (int i = 0; i < MaterialScratch.Count; i++)
            {
                Material material = MaterialScratch[i];
                if (material == null)
                {
                    continue;
                }

                // Aircraft exterior skin uses alpha-test cutouts at
                // queue 2450 (jet_mechanical). Those are opaque hull
                // surfaces for silhouette purposes; true transparent
                // and effect materials start at 2500.
                int queueLimit = owner is Aircraft ? 2500 : 2450;
                if (material.renderQueue >= queueLimit)
                {
                    return false;
                }

                string materialName = material.name;
                if (ContainsIgnoreCase(materialName, "afterburner") ||
                    ContainsIgnoreCase(materialName, "flame") ||
                    ContainsIgnoreCase(materialName, "nozzle_glow") ||
                    ContainsIgnoreCase(materialName, "glass") ||
                    ContainsIgnoreCase(materialName, "canopy") ||
                    IsLightMaterialName(materialName) ||
                    ContainsIgnoreCase(materialName, "screen") ||
                    ContainsIgnoreCase(materialName, "pilot") ||
                    ContainsIgnoreCase(materialName, "seat") ||
                    ContainsIgnoreCase(materialName, "interior") ||
                    ContainsIgnoreCase(materialName, "chocks") ||
                    ContainsIgnoreCase(materialName, "targetcam"))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsLightMaterialName(string value)
        {
            // Do not reject hull materials merely because they contain
            // "light" (LightTruck1, Aryx_LightFighter1_Skin). Only skip
            // actual lamp/light materials.
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            return value.StartsWith(
                       "light_",
                       System.StringComparison.OrdinalIgnoreCase) ||
                   value.EndsWith(
                       "_light",
                       System.StringComparison.OrdinalIgnoreCase) ||
                   ContainsIgnoreCase(value, "navlight") ||
                   ContainsIgnoreCase(value, "warninglight") ||
                   ContainsIgnoreCase(value, "landinglight") ||
                   ContainsIgnoreCase(value, "meshlight") ||
                   string.Equals(
                       value,
                       "light",
                       System.StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsCollisionProxy(string name)
        {
            // LOD1 collision meshes are the coarse visual hull in this
            // game. Allow colmesh/_lod entries; block standalone
            // collision proxies.
            if (ContainsIgnoreCase(name, "colmesh") ||
                ContainsIgnoreCase(name, "_lod"))
            {
                return false;
            }

            return ContainsIgnoreCase(name, "_col") ||
                   ContainsIgnoreCase(name, "collider") ||
                   ContainsIgnoreCase(name, "collision");
        }

        private static bool IsInteriorPartName(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            // Only clearly internal container names. Visible exterior
            // parts named cockpit, nozzle, gear, wheel, strut, or door
            // must stay in the mask; the target-local depth prepass
            // already rejects hidden interior geometry.
            return ContainsIgnoreCase(value, "weaponbay") ||
                   ContainsIgnoreCase(value, "weaponsbay") ||
                   ContainsIgnoreCase(value, "internal") ||
                   ContainsIgnoreCase(value, "interior") ||
                   ContainsIgnoreCase(value, "mechanical_internal");
        }

        private static bool ContainsIgnoreCase(string value, string term)
        {
            return !string.IsNullOrEmpty(value) &&
                   value.IndexOf(
                       term,
                       System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsExcludedLayer(int layer)
        {
            return layer == OwnAircraftIsolation.PanelLayer ||
                   layer == OwnAircraftIsolation.CockpitExternalLayer ||
                   layer == OwnAircraftIsolation.FeedLayer ||
                   layer == OwnAircraftIsolation.WorldOnlyLayer ||
                   layer == 5 ||   // UI
                   layer == 7 ||   // PP
                   layer == 8 ||   // TargetCamPP
                   layer == 9 ||   // HUD
                   layer == 13 ||  // Exclusion Zones
                   layer == 17 ||  // Editor SelectOnly
                   layer == 18;    // GrassBlockerProxy
        }
    }
}
