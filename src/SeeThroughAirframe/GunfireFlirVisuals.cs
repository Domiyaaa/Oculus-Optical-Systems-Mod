using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace SeeThroughAirframe
{
    /// <summary>
    /// Makes the game's real bullet tracers and muzzle flashes read as hot
    /// on the FLIR feed by swapping their textures/materials only while the
    /// FLIR camera renders. The main/cockpit views keep the original look.
    /// No screen-space overlay or per-shot source list is used.
    /// </summary>
    internal static class GunfireFlirVisuals
    {
        private const float TracerWidthScale = 1.5f;
        private const float TracerLengthScale = 1.1f;
        private const string TracerTextureProperty =
            "_SampleTexture2D_4a23e8fa52474aa99018c5263e5e75d7_Texture_1_Texture2D";

        private static readonly int EmissionColorId =
            Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId =
            Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId =
            Shader.PropertyToID("_Color");

        private static readonly List<Renderer> TracerList =
            new List<Renderer>(64);
        private static readonly HashSet<Renderer> TracerSet =
            new HashSet<Renderer>();
        private static readonly HashSet<int> RegisteredGunIds =
            new HashSet<int>();
        private static readonly List<ParticleSystemRenderer> MuzzleRenderers =
            new List<ParticleSystemRenderer>(64);
        private static readonly List<ParticleSystem> MuzzleSystems =
            new List<ParticleSystem>(64);
        private static readonly List<Renderer> SwapRenderers =
            new List<Renderer>(128);
        private static readonly List<Material> SwapOriginalMaterials =
            new List<Material>(128);
        private static readonly List<Vector3> SwapOriginalScales =
            new List<Vector3>(128);
        private static readonly List<bool> SwapScaleFlags =
            new List<bool>(128);
        private static readonly Dictionary<Material, Material>
            ParticleMaterialCache = new Dictionary<Material, Material>();
        private static readonly List<Material> CreatedMaterials =
            new List<Material>(8);

        private static Texture2D _flirTracerTexture;
        private static Material _flirTracerMaterial;
        private static int _lastSwappedTracers;
        private static int _lastSwappedMuzzles;
        private static int _totalSwappedTracers;
        private static int _totalSwappedMuzzles;

        public static bool Installed { get; private set; }
        public static string LastError { get; private set; } = "none";
        public static int RegisteredTracerCount => TracerList.Count;
        public static int RegisteredGunCount => RegisteredGunIds.Count;
        public static int RegisteredMuzzleCount => MuzzleRenderers.Count;
        public static int MuzzleSystemCount => MuzzleSystems.Count;
        public static int LastSwappedTracers => _lastSwappedTracers;
        public static int LastSwappedMuzzles => _lastSwappedMuzzles;
        public static int TotalSwappedTracers => _totalSwappedTracers;
        public static int TotalSwappedMuzzles => _totalSwappedMuzzles;
        public static int SwapRendererCount => SwapRenderers.Count;
        public static bool TracerMaterialReady => _flirTracerMaterial != null;
        public static string TracerTextureSummary =>
            _flirTracerTexture != null
                ? _flirTracerTexture.name + " " +
                  _flirTracerTexture.width + "x" +
                  _flirTracerTexture.height + " " +
                  _flirTracerTexture.format
                : "none";
        public static int CreatedMaterialCount => CreatedMaterials.Count;
        public static int ParticleMaterialCacheCount =>
            ParticleMaterialCache.Count;
        public static string TracerScaleSummary =>
            TracerWidthScale.ToString("0.00") + "x" +
            TracerLengthScale.ToString("0.00");

        public static void Install(Action<string> log)
        {
            if (Installed)
            {
                return;
            }

            try
            {
                Harmony harmony = new Harmony(
                    "HMDFLIROverlay.FlirGunfireVisuals");
                harmony.PatchAll(typeof(FlirGunSpawnBulletPatch));
                harmony.PatchAll(typeof(FlirTracerViewSetupPatch));
                Installed = true;
                LastError = "none";
                log?.Invoke(
                    "FLIR gunfire visual hooks installed (Harmony).");
            }
            catch (Exception exception)
            {
                Installed = false;
                LastError = exception.Message;
                log?.Invoke(
                    "FLIR gunfire visual hooks unavailable: " +
                    exception.Message);
            }
        }

        public static void RegisterTracer(BulletSim.TracerView tracer)
        {
            if (tracer == null)
            {
                return;
            }

            Renderer renderer = tracer.GetComponent<Renderer>();
            if (renderer == null || TracerSet.Contains(renderer))
            {
                return;
            }

            PruneTracerList();
            TracerSet.Add(renderer);
            TracerList.Add(renderer);
        }

        public static void RegisterGun(Gun gun)
        {
            if (gun == null)
            {
                return;
            }

            int id = gun.GetInstanceID();
            if (!RegisteredGunIds.Add(id))
            {
                return;
            }

            ParticleSystemRenderer[] renderers =
                gun.GetComponentsInChildren<ParticleSystemRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                ParticleSystemRenderer renderer = renderers[i];
                if (renderer == null ||
                    MuzzleRenderers.Contains(renderer))
                {
                    continue;
                }

                string objectName = renderer.gameObject.name;
                if (objectName.IndexOf(
                        "muzzle",
                        StringComparison.OrdinalIgnoreCase) < 0 &&
                    objectName.IndexOf(
                        "flash",
                        StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                MuzzleRenderers.Add(renderer);
                MuzzleSystems.Add(
                    renderer.GetComponent<ParticleSystem>());
            }
        }

        public static void BeginFlirRender()
        {
            RestoreFlirRender();
            _lastSwappedTracers = 0;
            _lastSwappedMuzzles = 0;

            PruneTracerList();
            for (int i = 0; i < TracerList.Count; i++)
            {
                Renderer renderer = TracerList[i];
                if (renderer == null ||
                    !renderer.enabled ||
                    !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (!EnsureFlirTracerMaterial(renderer))
                {
                    continue;
                }

                Vector3 scale = renderer.transform.localScale;
                SwapRenderers.Add(renderer);
                SwapOriginalMaterials.Add(renderer.sharedMaterial);
                SwapOriginalScales.Add(scale);
                SwapScaleFlags.Add(true);
                renderer.sharedMaterial = _flirTracerMaterial;
                renderer.transform.localScale = new Vector3(
                    scale.x * TracerWidthScale,
                    scale.y * TracerWidthScale,
                    scale.z * TracerLengthScale);
                _lastSwappedTracers++;
                _totalSwappedTracers++;
            }

            for (int i = 0; i < MuzzleRenderers.Count; i++)
            {
                ParticleSystemRenderer renderer = MuzzleRenderers[i];
                if (renderer == null ||
                    !renderer.enabled ||
                    !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                ParticleSystem system = i < MuzzleSystems.Count
                    ? MuzzleSystems[i]
                    : null;
                if (system != null &&
                    !system.IsAlive(true) &&
                    !system.isEmitting)
                {
                    continue;
                }

                Material source = renderer.sharedMaterial;
                if (source == null)
                {
                    continue;
                }

                Material flirMaterial = GetOrCreateParticleMaterial(source);
                if (flirMaterial == null)
                {
                    continue;
                }

                SwapRenderers.Add(renderer);
                SwapOriginalMaterials.Add(source);
                SwapOriginalScales.Add(Vector3.one);
                SwapScaleFlags.Add(false);
                renderer.sharedMaterial = flirMaterial;
                _lastSwappedMuzzles++;
                _totalSwappedMuzzles++;
            }
        }

        public static void EndFlirRender()
        {
            RestoreFlirRender();
        }

        public static void RestoreFlirRender()
        {
            for (int i = SwapRenderers.Count - 1; i >= 0; i--)
            {
                Renderer renderer = SwapRenderers[i];
                if (renderer == null)
                {
                    continue;
                }

                if (i < SwapOriginalMaterials.Count)
                {
                    renderer.sharedMaterial = SwapOriginalMaterials[i];
                }

                if (i < SwapScaleFlags.Count &&
                    SwapScaleFlags[i] &&
                    i < SwapOriginalScales.Count)
                {
                    renderer.transform.localScale = SwapOriginalScales[i];
                }
            }

            SwapRenderers.Clear();
            SwapOriginalMaterials.Clear();
            SwapOriginalScales.Clear();
            SwapScaleFlags.Clear();
        }

        public static void Dispose()
        {
            RestoreFlirRender();
            TracerList.Clear();
            TracerSet.Clear();
            RegisteredGunIds.Clear();
            MuzzleRenderers.Clear();
            MuzzleSystems.Clear();
            ParticleMaterialCache.Clear();
            for (int i = 0; i < CreatedMaterials.Count; i++)
            {
                if (CreatedMaterials[i] != null)
                {
                    UnityEngine.Object.Destroy(CreatedMaterials[i]);
                }
            }

            CreatedMaterials.Clear();
            _flirTracerMaterial = null;
            if (_flirTracerTexture != null)
            {
                UnityEngine.Object.Destroy(_flirTracerTexture);
                _flirTracerTexture = null;
            }
        }

        private static void PruneTracerList()
        {
            if (TracerList.Count == 0)
            {
                return;
            }

            bool needsPrune = false;
            for (int i = 0; i < TracerList.Count; i++)
            {
                Renderer renderer = TracerList[i];
                if (renderer == null || renderer.gameObject == null)
                {
                    needsPrune = true;
                    break;
                }
            }

            if (!needsPrune)
            {
                return;
            }

            TracerSet.Clear();
            for (int i = TracerList.Count - 1; i >= 0; i--)
            {
                Renderer renderer = TracerList[i];
                if (renderer == null || renderer.gameObject == null)
                {
                    TracerList.RemoveAt(i);
                    continue;
                }

                TracerSet.Add(renderer);
            }
        }

        private static bool EnsureFlirTracerMaterial(Renderer renderer)
        {
            if (_flirTracerMaterial != null)
            {
                return true;
            }

            Material source = renderer != null
                ? renderer.sharedMaterial
                : null;
            if (source == null)
            {
                return false;
            }

            try
            {
                Material material = new Material(source)
                {
                    name = "PilotVisionFlirTracer",
                    hideFlags = HideFlags.HideAndDontSave
                };
                material.SetColor(
                    EmissionColorId,
                    new Color(1f, 1f, 0.04f, 1f));
                if (material.HasProperty(BaseColorId))
                {
                    material.SetColor(BaseColorId, Color.black);
                }

                if (_flirTracerTexture == null)
                {
                    _flirTracerTexture = BuildFlirTracerTexture();
                }

                if (_flirTracerTexture != null &&
                    material.HasProperty(TracerTextureProperty))
                {
                    material.SetTexture(
                        TracerTextureProperty,
                        _flirTracerTexture);
                }

                CreatedMaterials.Add(material);
                _flirTracerMaterial = material;
                return true;
            }
            catch (Exception exception)
            {
                LastError = exception.Message;
                return false;
            }
        }

        private static Texture2D BuildFlirTracerTexture()
        {
            const int width = 256;
            const int height = 64;
            Color32[] pixels = new Color32[width * height];
            Color32 clear = new Color32(0, 0, 0, 255);
            Color32 hot = new Color32(255, 255, 255, 255);
            for (int y = 0; y < height; y++)
            {
                bool band = y >= 10 && y <= 53;
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    bool inside = band && x >= 2 && x <= width - 3;
                    pixels[row + x] = inside ? hot : clear;
                }
            }

            Texture2D texture = new Texture2D(
                width,
                height,
                TextureFormat.RGBA32,
                true,
                false)
            {
                name = "PilotVisionFlirTracerTexture",
                filterMode = FilterMode.Bilinear,
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static Material GetOrCreateParticleMaterial(
            Material source)
        {
            if (source == null)
            {
                return null;
            }

            Material cached;
            if (ParticleMaterialCache.TryGetValue(source, out cached))
            {
                return cached;
            }

            try
            {
                Material material = new Material(source)
                {
                    name = "PilotVisionFlirMuzzle_" + source.name,
                    hideFlags = HideFlags.HideAndDontSave
                };
                material.EnableKeyword("_EMISSION");
                material.SetColor(
                    EmissionColorId,
                    new Color(1f, 1f, 0.04f, 1f));
                if (material.HasProperty(BaseColorId))
                {
                    material.SetColor(BaseColorId, Color.white);
                }

                if (material.HasProperty(ColorId))
                {
                    material.SetColor(ColorId, Color.white);
                }

                CreatedMaterials.Add(material);
                ParticleMaterialCache[source] = material;
                return material;
            }
            catch (Exception exception)
            {
                LastError = exception.Message;
                ParticleMaterialCache[source] = null;
                return null;
            }
        }
    }

    [HarmonyPatch(typeof(Gun), "SpawnBullet", new Type[] { typeof(float) })]
    internal static class FlirGunSpawnBulletPatch
    {
        private static void Postfix(Gun __instance)
        {
            GunfireFlirVisuals.RegisterGun(__instance);
        }
    }

    [HarmonyPatch(
        typeof(BulletSim.TracerView),
        nameof(BulletSim.TracerView.Setup))]
    internal static class FlirTracerViewSetupPatch
    {
        private static void Postfix(BulletSim.TracerView __instance)
        {
            GunfireFlirVisuals.RegisterTracer(__instance);
        }
    }
}
