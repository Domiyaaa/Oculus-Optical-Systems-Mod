using System.Collections.Generic;
using UnityEngine;

namespace SeeThroughAirframe
{
    internal enum ExplosionParticleClass
    {
        Ignore,
        Flash,
        Fire,
        Smoke,
        Dust,
        Debris,
        Vapour,
        Glow
    }

    internal sealed class PrefabParticleSource
    {
        public ParticleSystemRenderer Renderer;
        public ParticleSystem System;
        public ExplosionParticleClass Class;
        public int Channel;
        public int Priority;
        public Texture Texture;
        public Material Material;
        public float Intensity;
        public bool IsTrail;
        public bool IsMeshOrStretch;
        public bool IsFlashAsFire;
    }

    // Prefab-native explosion description. The spawned prefab instance is
    // the authority: its particle systems already encode yield, size,
    // lifetime and colour, so the mask only has to re-shade them.
    internal static class ExplosionPrefab
    {
        public static Transform ResolveRoot(Transform transform)
        {
            if (transform == null)
            {
                return null;
            }

            Transform current = transform;
            for (int i = 0; i < 64 && current != null; i++)
            {
                Transform parent = current.parent;
                if (parent == null ||
                    parent == Datum.origin ||
                    parent.name.IndexOf(
                        "Datum",
                        System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    break;
                }

                current = parent;
            }

            return ExplosionIdentity.IsInvalidEffectRoot(current)
                ? null
                : current;
        }

        public static ExplosionParticleClass Classify(
            string leafName,
            string materialName,
            string nameChain)
        {
            string leaf =
                (leafName ?? string.Empty).ToLowerInvariant();
            string material =
                (materialName ?? string.Empty).ToLowerInvariant();
            string text = leaf + "|" + material;

            // Classify by the renderer's own name first. The ancestor
            // chain can contain the prefab root, and roots such as
            // explosion_1000kg_dusty would otherwise turn every child
            // (including fireball_particles) into Dust.
            if (text.Contains("wilson") ||
                text.Contains("basesurge") ||
                text.Contains("basespray") ||
                text.Contains("foam") ||
                text.Contains("ripple") ||
                text.Contains("waterspray") ||
                text.Contains("pillar"))
            {
                return ExplosionParticleClass.Vapour;
            }

            if (leaf.Contains("basecloud") ||
                leaf.Contains("dust"))
            {
                return ExplosionParticleClass.Dust;
            }

            if (leaf.Contains("flash") ||
                leaf.Contains("muzzleflash"))
            {
                // The 1 kg prefab's flash uses fire_billowy: it is a
                // 25-particle 8x8 fireball, not a muzzle flash.
                if (material.Contains("fire_billowy") ||
                    material.Contains("fireball1"))
                {
                    return ExplosionParticleClass.Fire;
                }

                return ExplosionParticleClass.Flash;
            }

            if (text.Contains("shrapnel") ||
                text.Contains("spark") ||
                text.Contains("ember") ||
                text.Contains("fragment") ||
                text.Contains("clump") ||
                text.Contains("streamer"))
            {
                return ExplosionParticleClass.Debris;
            }

            if (text.Contains("smoke") ||
                text.Contains("cloud") ||
                text.Contains("mushroom") ||
                text.Contains("stem") ||
                text.Contains("updraft") ||
                text.Contains("cauliflower"))
            {
                return ExplosionParticleClass.Smoke;
            }

            if (text.Contains("glow"))
            {
                return ExplosionParticleClass.Glow;
            }

            if (text.Contains("fire") ||
                text.Contains("flame"))
            {
                return ExplosionParticleClass.Fire;
            }

            // Fall back to the ancestor chain only when the leaf and
            // material are generic. Strip the dusty variant suffix so
            // it cannot contaminate every child.
            string chain = (nameChain ?? string.Empty)
                .ToLowerInvariant()
                .Replace("_dusty", string.Empty)
                .Replace("dusty", string.Empty);
            if (chain.Contains("wilson") ||
                chain.Contains("basesurge") ||
                chain.Contains("basespray") ||
                chain.Contains("foam") ||
                chain.Contains("ripple") ||
                chain.Contains("waterspray") ||
                chain.Contains("pillar"))
            {
                return ExplosionParticleClass.Vapour;
            }

            if (chain.Contains("basecloud") ||
                chain.Contains("grounddust") ||
                chain.Contains("persistentdust") ||
                chain.Contains("fastdust") ||
                chain.Contains("dust_"))
            {
                return ExplosionParticleClass.Dust;
            }

            if (chain.Contains("shrapnel") ||
                chain.Contains("spark") ||
                chain.Contains("ember") ||
                chain.Contains("fragment") ||
                chain.Contains("clump") ||
                chain.Contains("streamer"))
            {
                return ExplosionParticleClass.Debris;
            }

            if (chain.Contains("smoke") ||
                chain.Contains("cloud") ||
                chain.Contains("mushroom") ||
                chain.Contains("stem") ||
                chain.Contains("updraft") ||
                chain.Contains("cauliflower"))
            {
                return ExplosionParticleClass.Smoke;
            }

            if (chain.Contains("glow"))
            {
                return ExplosionParticleClass.Glow;
            }

            if (chain.Contains("fire") ||
                chain.Contains("flame"))
            {
                return ExplosionParticleClass.Fire;
            }

            return ExplosionParticleClass.Ignore;
        }

        public static ExplosionRole RoleForRoot(string rootName)
        {
            if (Contains(rootName, "storagetankexplosion"))
            {
                return ExplosionRole.Tank;
            }

            if (Contains(rootName, "ammocookoffnaval_fire"))
            {
                return ExplosionRole.CookoffFire;
            }

            if (Contains(rootName, "ammocookoff"))
            {
                return ExplosionRole.Cookoff;
            }

            if (Contains(rootName, "explosion_1kt") ||
                Contains(rootName, "explosion_20kt") ||
                Contains(rootName, "explosion_250kt"))
            {
                return ExplosionRole.Strategic;
            }

            return ExplosionRole.Standard;
        }

        // Visual authority from the authored prefab. Zero means the
        // hook/name yield should be used.
        public static float BaselineVisualYieldKg(string rootName)
        {
            if (Contains(rootName, "storagetankexplosion"))
            {
                return 10000f;
            }

            if (Contains(rootName, "ammocookoffnaval_blast"))
            {
                return 30000f;
            }

            if (Contains(rootName, "ammocookoffnaval_fire"))
            {
                return 10000f;
            }

            if (Contains(rootName, "ammocookoff5tcontainer"))
            {
                return 5000f;
            }

            if (Contains(rootName, "ammocookoff10tcontainer"))
            {
                return 10000f;
            }

            if (Contains(rootName, "ammocookoff50tcontainer"))
            {
                return 15000f;
            }

            if (Contains(rootName, "explosion_250kt"))
            {
                return 250000000f;
            }

            if (Contains(rootName, "explosion_20kt"))
            {
                return 20000000f;
            }

            if (Contains(rootName, "explosion_1kt"))
            {
                return 1500000f;
            }

            if (Contains(rootName, "explosion_10000kg"))
            {
                return 10000f;
            }

            return 0f;
        }

        // Blast authority from the authored shockwave/audio values.
        // Zero means the hook/name yield should be used.
        public static float BaselineBlastYieldKg(string rootName)
        {
            if (Contains(rootName, "storagetankexplosion"))
            {
                return 1500f;
            }

            if (Contains(rootName, "ammocookoffnaval_blast"))
            {
                return 300f;
            }

            if (Contains(rootName, "ammocookoff5tcontainer"))
            {
                return 2500f;
            }

            if (Contains(rootName, "ammocookoff10tcontainer"))
            {
                return 5000f;
            }

            if (Contains(rootName, "ammocookoff50tcontainer"))
            {
                return 15000f;
            }

            if (Contains(rootName, "explosion_250kt"))
            {
                return 250000000f;
            }

            if (Contains(rootName, "explosion_20kt"))
            {
                return 20000000f;
            }

            if (Contains(rootName, "explosion_1kt"))
            {
                return 1500000f;
            }

            if (Contains(rootName, "explosion_10000kg"))
            {
                return 10000f;
            }

            return 0f;
        }

        private static bool Contains(string value, string token)
        {
            return !string.IsNullOrEmpty(value) &&
                   value.IndexOf(
                       token,
                       System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static int ChannelFor(ExplosionParticleClass value)
        {
            switch (value)
            {
                case ExplosionParticleClass.Flash:
                case ExplosionParticleClass.Fire:
                case ExplosionParticleClass.Debris:
                    return 0;
                case ExplosionParticleClass.Smoke:
                    return 1;
                case ExplosionParticleClass.Dust:
                case ExplosionParticleClass.Vapour:
                case ExplosionParticleClass.Glow:
                    return 2;
                default:
                    return 3;
            }
        }

        public static int PriorityFor(ExplosionParticleClass value)
        {
            switch (value)
            {
                case ExplosionParticleClass.Flash:
                    return 7;
                case ExplosionParticleClass.Fire:
                    return 6;
                case ExplosionParticleClass.Debris:
                    return 5;
                case ExplosionParticleClass.Smoke:
                    return 4;
                case ExplosionParticleClass.Dust:
                    return 3;
                case ExplosionParticleClass.Vapour:
                    return 2;
                case ExplosionParticleClass.Glow:
                    return 1;
                default:
                    return 0;
            }
        }

        public static void CollectSources(
            Transform root,
            List<PrefabParticleSource> target)
        {
            target.Clear();
            if (root == null)
            {
                return;
            }

            ParticleSystemRenderer[] renderers =
                root.GetComponentsInChildren<ParticleSystemRenderer>(
                    true);
            for (int i = 0; i < renderers.Length; i++)
            {
                ParticleSystemRenderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                ParticleSystem system =
                    renderer.GetComponent<ParticleSystem>();
                if (system == null)
                {
                    system =
                        renderer.GetComponentInParent<ParticleSystem>();
                }

                Material shared = renderer.sharedMaterial;
                Texture texture = null;
                if (shared != null)
                {
                    texture = shared.mainTexture;
                    if (texture == null &&
                        shared.HasProperty("_BaseMap"))
                    {
                        texture = shared.GetTexture("_BaseMap");
                    }
                }

                string chain = ExplosionIdentity.NameChain(
                    renderer.transform,
                    4);
                string materialName = shared != null
                    ? shared.name
                    : string.Empty;
                ExplosionParticleClass classification =
                    Classify(
                        renderer.name,
                        materialName,
                        chain);
                if (classification == ExplosionParticleClass.Glow)
                {
                    // Bloom markers such as persistentGlow are not
                    // geometry; drawing them covers the whole feed.
                    continue;
                }

                if (classification == ExplosionParticleClass.Ignore &&
                    texture == null)
                {
                    continue;
                }

                bool flashAsFire =
                    classification == ExplosionParticleClass.Fire &&
                    (chain.IndexOf(
                         "flash",
                         System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                     materialName.IndexOf(
                         "flash",
                         System.StringComparison.OrdinalIgnoreCase) >= 0);

                target.Add(new PrefabParticleSource
                {
                    Renderer = renderer,
                    System = system,
                    Class = classification,
                    Channel = ChannelFor(classification),
                    Priority = PriorityFor(classification),
                    Texture = texture,
                    IsTrail = renderer.trailMaterial != null,
                    IsFlashAsFire = flashAsFire,
                    IsMeshOrStretch =
                        renderer.renderMode ==
                            ParticleSystemRenderMode.Mesh ||
                        renderer.renderMode ==
                            ParticleSystemRenderMode.Stretch
                });
            }
        }
    }
}
