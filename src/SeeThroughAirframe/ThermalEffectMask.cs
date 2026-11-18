using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeeThroughAirframe
{
    // Draws a thermal mask for smoke, afterburner, heat haze, contrails,
    // and KROP effects. The original renderers are hidden while the FLIR
    // session is active so these effects only appear in the HMD feed.
    internal sealed class ThermalEffectMask
    {
        private const float RefreshInterval = 0.75f;
        private const float MaxRange = 10000f;
        private const float FadeStart = 9000f;
        private const float DefaultFadeOut = 1.5f;
        private const int MaxUnmatchedNames = 12;

        private sealed class Source
        {
            public Renderer Renderer;
            public ParticleSystem Particle;
            public TrailRenderer Trail;
            public Material Material;
            public Texture Texture;
            public string SearchText;
            public bool IsParticle;
            public bool IsTrail;
            public bool IsLine;
            public bool OwnAircraft;
            public bool OwnVisibleEffect;
            public bool IsKrop;
            public bool ColdEffect;
            public bool UseRgbShape;
            public bool DamageOrMissile;
            public bool HeatBlur;
            public bool OwnSmoke;
            public bool Excluded;
            public bool HideFromScene;
            public bool MaskEligible;
            public bool Seen;
            public bool HiddenByUs;
            public bool OriginallyForcedOff;
            public float BaseAlpha = 1f;
            public float Alpha = 1f;
            public float LastActiveTime;
            public float Distance;
            public float ScreenSize;
            public bool InRange;
        }

        private readonly List<Source> _sources = new List<Source>();
        private readonly Dictionary<Renderer, Source> _lookup =
            new Dictionary<Renderer, Source>();
        private readonly List<Source> _remove = new List<Source>();
        private readonly HashSet<string> _unmatchedNames =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly StringBuilder _unmatched = new StringBuilder(256);
        private readonly StringBuilder _summary = new StringBuilder(256);
        private readonly StringBuilder _maskSummary = new StringBuilder(256);
        private readonly StringBuilder _kropSummary = new StringBuilder(256);
        private readonly StringBuilder _heatSummary = new StringBuilder(256);
        private readonly StringBuilder _largestSummary = new StringBuilder(128);
        private readonly StringBuilder _textureSummary = new StringBuilder(256);
        private readonly StringBuilder _shapeSummary = new StringBuilder(256);
        private readonly StringBuilder _excludedSummary = new StringBuilder(256);
        private readonly StringBuilder _hiddenSummary = new StringBuilder(256);
        private readonly CommandBuffer _commandBuffer = new CommandBuffer();

        private Shader _shader;
        private Material _material;
        private RenderTexture _maskTexture;
        private Texture2D _fallbackTexture;
        private Aircraft _ownAircraft;
        private float _fadeOut = DefaultFadeOut;
        private float _zoom = 1f;
        private bool _includeDamageSmoke;
        private float _maxHeatBlurScreenSize = 0.75f;
        private bool _maskHighResolution;
        private float _nextRefresh;
        private bool _active;
        private int _maskDrawnCount;

        public ThermalEffectMask(Shader shader = null)
        {
            _commandBuffer.name = "SeeThroughAirframeThermalEffectMask";
            SetShader(shader);
        }

        public void SetShader(Shader shader)
        {
            if (_shader == shader)
            {
                return;
            }

            _shader = shader;
            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
                _material = null;
            }

            if (_shader != null)
            {
                LastError = string.Empty;
            }
        }

        public bool Active => _active;
        public int SourceCount => _sources.Count;
        public int MaskSourceCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    Source source = _sources[i];
                    if (source.MaskEligible &&
                        source.Alpha > 0.01f &&
                        source.InRange)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int ParticleCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    if (_sources[i].IsParticle)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int MeshCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    Source source = _sources[i];
                    if (!source.IsParticle && !source.IsTrail &&
                        !source.IsLine)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int TrailCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    Source source = _sources[i];
                    if (source.IsTrail || source.IsLine)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int InRangeCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    Source source = _sources[i];
                    if (!source.Excluded && source.InRange)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int OutOfRangeCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    Source source = _sources[i];
                    if (!source.Excluded && !source.InRange)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int FadedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    Source source = _sources[i];
                    if (source.Alpha > 0.01f && source.Alpha < 0.99f)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int HiddenCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    if (_sources[i].HiddenByUs)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int KropCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    if (_sources[i].IsKrop)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int ColdCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    if (_sources[i].ColdEffect)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int HotCount => SourceCount - ColdCount;

        public int ExcludedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    if (_sources[i].Excluded)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int HeatBlurCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    if (_sources[i].HeatBlur)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int HeatBlurSkippedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    Source source = _sources[i];
                    if (source.HeatBlur &&
                        source.Excluded &&
                        !source.DamageOrMissile &&
                        !source.OwnSmoke)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int HiddenMeshCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _sources.Count; i++)
                {
                    Source source = _sources[i];
                    if (source.HiddenByUs &&
                        !source.IsParticle &&
                        !source.IsTrail &&
                        !source.IsLine)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public string MaskResolution =>
            _maskTexture != null
                ? _maskTexture.width + "x" + _maskTexture.height
                : "none";

        public int MaskDrawnCount => _maskDrawnCount;
        public float LastRenderTime { get; private set; }
        public string LastError { get; private set; } = string.Empty;

        public float MaskAgeMs =>
            LastRenderTime > 0f
                ? Mathf.Max(0f, Time.unscaledTime - LastRenderTime) * 1000f
                : -1f;

        public bool MaskStale =>
            _active &&
            LastRenderTime > 0f &&
            Time.unscaledTime - LastRenderTime > 0.75f;

        public string BuildSummary()
        {
            _summary.Length = 0;
            AppendNames(_summary, false, 16);
            return _summary.ToString();
        }

        public string BuildMaskSummary()
        {
            _maskSummary.Length = 0;
            AppendNames(_maskSummary, true, 16);
            return _maskSummary.ToString();
        }

        public string BuildKropSummary()
        {
            _kropSummary.Length = 0;
            HashSet<string> seen = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            int shown = 0;
            for (int i = 0; i < _sources.Count && shown < 16; i++)
            {
                Source source = _sources[i];
                if (!source.IsKrop || source.Renderer == null)
                {
                    continue;
                }

                if (!seen.Add(source.Renderer.gameObject.name))
                {
                    continue;
                }

                if (shown > 0)
                {
                    _kropSummary.Append(", ");
                }

                _kropSummary.Append(source.Renderer.gameObject.name);
                shown++;
            }

            return _kropSummary.ToString();
        }

        public string BuildHeatSummary()
        {
            _heatSummary.Length = 0;
            HashSet<string> seen = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            int shown = 0;
            for (int i = 0; i < _sources.Count && shown < 16; i++)
            {
                Source source = _sources[i];
                if (!source.MaskEligible || source.Renderer == null)
                {
                    continue;
                }

                if (!seen.Add(source.Renderer.gameObject.name))
                {
                    continue;
                }

                if (shown > 0)
                {
                    _heatSummary.Append(", ");
                }

                _heatSummary.Append(
                    source.ColdEffect ? "C:" : "H:");
                _heatSummary.Append(
                    source.Renderer.gameObject.name);
                shown++;
            }

            return _heatSummary.ToString();
        }

        public string BuildTextureSummary()
        {
            _textureSummary.Length = 0;
            AppendDetails(_textureSummary, 16, false);
            return _textureSummary.ToString();
        }

        public string BuildShapeSummary()
        {
            _shapeSummary.Length = 0;
            AppendDetails(_shapeSummary, 16, true);
            return _shapeSummary.ToString();
        }

        public string BuildExcludedSummary()
        {
            _excludedSummary.Length = 0;
            HashSet<string> seen = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            int shown = 0;
            for (int i = 0; i < _sources.Count && shown < 16; i++)
            {
                Source source = _sources[i];
                if (!source.Excluded || source.Renderer == null)
                {
                    continue;
                }

                if (!seen.Add(source.Renderer.gameObject.name))
                {
                    continue;
                }

                if (shown > 0)
                {
                    _excludedSummary.Append(", ");
                }

                _excludedSummary.Append(
                    source.Renderer.gameObject.name);
                shown++;
            }

            return _excludedSummary.ToString();
        }

        public string BuildHiddenSummary()
        {
            _hiddenSummary.Length = 0;
            HashSet<string> seen = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            int shown = 0;
            for (int i = 0; i < _sources.Count && shown < 16; i++)
            {
                Source source = _sources[i];
                if (!source.HiddenByUs || source.Renderer == null)
                {
                    continue;
                }

                if (!seen.Add(source.Renderer.gameObject.name))
                {
                    continue;
                }

                if (shown > 0)
                {
                    _hiddenSummary.Append(", ");
                }

                _hiddenSummary.Append(
                    source.Renderer.gameObject.name);
                shown++;
            }

            return _hiddenSummary.ToString();
        }

        public string BuildLargestSummary()
        {
            Source largest = null;
            for (int i = 0; i < _sources.Count; i++)
            {
                Source source = _sources[i];
                if (!source.MaskEligible || source.Renderer == null)
                {
                    continue;
                }

                if (largest == null ||
                    source.ScreenSize > largest.ScreenSize)
                {
                    largest = source;
                }
            }

            if (largest == null)
            {
                return string.Empty;
            }

            _largestSummary.Length = 0;
            _largestSummary.Append(largest.Renderer.gameObject.name)
                .Append(' ')
                .Append(largest.ColdEffect ? "cold" : "hot")
                .Append(largest.HeatBlur ? "/heatblur" : string.Empty)
                .Append(" tex=")
                .Append(largest.Texture != null
                    ? largest.Texture.name
                    : "fallback")
                .Append(" shape=")
                .Append(largest.UseRgbShape ? "R" : "A")
                .Append(" size=")
                .Append(largest.ScreenSize.ToString("0.00"))
                .Append(" dist=")
                .Append(largest.Distance.ToString("0"))
                .Append('m');
            return _largestSummary.ToString();
        }

        public string BuildUnmatchedSummary()
        {
            _unmatched.Length = 0;
            foreach (string name in _unmatchedNames)
            {
                if (_unmatched.Length > 0)
                {
                    _unmatched.Append(", ");
                }

                _unmatched.Append(name);
            }

            return _unmatched.ToString();
        }

        public void Update(
            bool active,
            Camera camera,
            Aircraft ownAircraft,
            float fadeOut,
            float zoom,
            bool includeDamageSmoke,
            float maxHeatBlurScreenSize)
        {
            if (!active || camera == null)
            {
                Restore();
                return;
            }

            EnsureShader();
            if (_shader == null)
            {
                Restore();
                return;
            }

            _fadeOut = Mathf.Max(0.1f, fadeOut);
            _zoom = Mathf.Max(1f, zoom);
            _includeDamageSmoke = includeDamageSmoke;
            _maxHeatBlurScreenSize = Mathf.Max(
                0.1f,
                maxHeatBlurScreenSize);
            float now = Time.unscaledTime;
            if (now >= _nextRefresh || _ownAircraft != ownAircraft)
            {
                _nextRefresh = now + RefreshInterval;
                _ownAircraft = ownAircraft;
                RefreshSources(camera, ownAircraft);
            }

            for (int i = 0; i < _sources.Count; i++)
            {
                UpdateSourceState(_sources[i], camera, now);
            }

            ApplyVisibility();

            if (LastRenderTime > 0f &&
                now - LastRenderTime > 0.75f)
            {
                Shader.SetGlobalFloat(
                    PilotVisionGlobals.EffectMaskActive,
                    0f);
            }

            _active = true;
        }

        public void RenderMask(Camera camera)
        {
            if (!_active || camera == null)
            {
                Shader.SetGlobalFloat(
                    PilotVisionGlobals.EffectMaskActive,
                    0f);
                return;
            }

            RenderTexture feed = camera.targetTexture;
            if (feed == null)
            {
                Shader.SetGlobalFloat(
                    PilotVisionGlobals.EffectMaskActive,
                    0f);
                return;
            }

            EnsureMaskTexture(feed);
            if (_maskTexture == null || _material == null)
            {
                Shader.SetGlobalFloat(
                    PilotVisionGlobals.EffectMaskActive,
                    0f);
                return;
            }

            _maskDrawnCount = 0;
            Matrix4x4 maskViewProjection =
                GL.GetGPUProjectionMatrix(camera.projectionMatrix, true) *
                camera.worldToCameraMatrix;
            Shader.SetGlobalMatrix(
                PilotVisionGlobals.EffectMaskVP,
                maskViewProjection);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.EffectMaskFlipY,
                0f);

            _commandBuffer.Clear();
            _commandBuffer.SetRenderTarget(_maskTexture);
            _commandBuffer.ClearRenderTarget(
                true,
                true,
                Color.black,
                1f);

            for (int i = 0; i < _sources.Count; i++)
            {
                Source source = _sources[i];
                if (!source.MaskEligible || source.Renderer == null)
                {
                    continue;
                }

                float rangeAlpha = GetRangeAlpha(source.Distance);
                float sizeAlpha = Mathf.Clamp01(
                    2f / Mathf.Max(2f, source.ScreenSize));
                float alpha = source.Alpha * rangeAlpha * sizeAlpha;
                if (alpha <= 0.01f)
                {
                    continue;
                }

                Renderer renderer = source.Renderer;
                if (!renderer.enabled ||
                    !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (source.HiddenByUs)
                {
                    renderer.forceRenderingOff = false;
                }

                Texture texture = source.Texture != null
                    ? source.Texture
                    : (Texture)GetFallbackTexture();
                _commandBuffer.SetGlobalTexture(
                    PilotVisionGlobals.ParticleMaskTex,
                    texture);
                _commandBuffer.SetGlobalFloat(
                    PilotVisionGlobals.ParticleMaskAlpha,
                    alpha);
                _commandBuffer.SetGlobalFloat(
                    PilotVisionGlobals.ParticleMaskCold,
                    source.ColdEffect ? 1f : 0f);
                _commandBuffer.SetGlobalFloat(
                    PilotVisionGlobals.ParticleMaskVertexColor,
                    source.IsParticle || source.IsTrail ||
                    source.IsLine
                        ? 1f
                        : 0f);
                _commandBuffer.SetGlobalFloat(
                    PilotVisionGlobals.ParticleMaskShapeMode,
                    source.UseRgbShape ? 1f : 0f);

                int submeshes = renderer.sharedMaterials != null
                    ? renderer.sharedMaterials.Length
                    : 0;
                if (submeshes <= 0)
                {
                    submeshes = 1;
                }

                for (int submesh = 0; submesh < submeshes; submesh++)
                {
                    _commandBuffer.DrawRenderer(
                        renderer,
                        _material,
                        submesh,
                        0);
                }

                _maskDrawnCount++;
            }

            Graphics.ExecuteCommandBuffer(_commandBuffer);

            for (int i = 0; i < _sources.Count; i++)
            {
                Source source = _sources[i];
                if (source.HiddenByUs && source.Renderer != null)
                {
                    source.Renderer.forceRenderingOff = true;
                }
            }

            Shader.SetGlobalTexture(
                PilotVisionGlobals.EffectMask,
                _maskTexture);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.EffectMaskOpacity,
                1f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.EffectMaskFeather,
                1.25f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.EffectMaskGlow,
                1f);
            Shader.SetGlobalFloat(
                PilotVisionGlobals.EffectMaskActive,
                1f);
            LastRenderTime = Time.unscaledTime;
        }

        public void Restore()
        {
            RestoreVisibility();
            _sources.Clear();
            _lookup.Clear();
            _remove.Clear();
            _unmatchedNames.Clear();
            _unmatched.Length = 0;
            _maskDrawnCount = 0;
            _active = false;
            Shader.SetGlobalFloat(
                PilotVisionGlobals.EffectMaskActive,
                0f);
        }

        public void Dispose()
        {
            Restore();
            ReleaseMaskTexture();
            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
                _material = null;
            }

            if (_fallbackTexture != null)
            {
                UnityEngine.Object.Destroy(_fallbackTexture);
                _fallbackTexture = null;
            }

            try
            {
                _commandBuffer.Release();
            }
            catch
            {
            }
        }

        private void EnsureShader()
        {
            if (_shader == null)
            {
                _shader = Shader.Find(
                    "SeeThroughAirframe/ThermalEffectMask");
                if (_shader == null)
                {
                    LastError =
                        "thermal effect mask shader missing";
                    return;
                }
            }

            if (_material == null)
            {
                _material = new Material(_shader)
                {
                    name = "SeeThroughAirframeThermalEffectMask",
                    hideFlags = HideFlags.DontSave
                };
            }

            LastError = string.Empty;
        }

        private void RefreshSources(
            Camera camera,
            Aircraft ownAircraft)
        {
            for (int i = 0; i < _sources.Count; i++)
            {
                _sources[i].Seen = false;
            }

            _unmatchedNames.Clear();
            ParticleSystemRenderer[] particles =
                UnityEngine.Object.FindObjectsOfType<ParticleSystemRenderer>();
            for (int i = 0; i < particles.Length; i++)
            {
                AddCandidate(particles[i], ownAircraft, true);
            }

            MeshRenderer[] meshes =
                UnityEngine.Object.FindObjectsOfType<MeshRenderer>();
            for (int i = 0; i < meshes.Length; i++)
            {
                AddCandidate(meshes[i], ownAircraft, false);
            }

            TrailRenderer[] trails =
                UnityEngine.Object.FindObjectsOfType<TrailRenderer>();
            for (int i = 0; i < trails.Length; i++)
            {
                AddCandidate(trails[i], ownAircraft, false);
            }

            LineRenderer[] lines =
                UnityEngine.Object.FindObjectsOfType<LineRenderer>();
            for (int i = 0; i < lines.Length; i++)
            {
                AddCandidate(lines[i], ownAircraft, false);
            }

            _remove.Clear();
            for (int i = 0; i < _sources.Count; i++)
            {
                Source source = _sources[i];
                if (!source.Seen)
                {
                    _remove.Add(source);
                }
            }

            for (int i = 0; i < _remove.Count; i++)
            {
                Source source = _remove[i];
                RestoreSource(source);
                _sources.Remove(source);
                if (source.Renderer != null)
                {
                    _lookup.Remove(source.Renderer);
                }
            }

            _remove.Clear();
        }

        private void AddCandidate(
            Renderer renderer,
            Aircraft ownAircraft,
            bool particle)
        {
            if (renderer == null ||
                !renderer.enabled ||
                !renderer.gameObject.activeInHierarchy)
            {
                return;
            }

            int layer = renderer.gameObject.layer;
            if (layer == OwnAircraftIsolation.PanelLayer)
            {
                return;
            }

            string nameText = BuildNameText(renderer);
            string searchText = BuildSearchText(renderer);
            bool meshLike = !particle &&
                !(renderer is TrailRenderer) &&
                !(renderer is LineRenderer);
            bool matched = meshLike
                ? ContainsMeshEffectTerm(nameText)
                : ContainsEffectTerm(searchText);
            if (!matched)
            {
                AddUnmatched(renderer);
                return;
            }

            Source source;
            if (!_lookup.TryGetValue(renderer, out source))
            {
                source = new Source
                {
                    Renderer = renderer
                };
                _sources.Add(source);
                _lookup.Add(renderer, source);
            }

            source.Seen = true;
            source.Material = renderer.sharedMaterial;
            source.Texture = FindTexture(source.Material);
            if (source.Texture == null &&
                renderer is ParticleSystemRenderer trailRenderer &&
                trailRenderer.trailMaterial != null)
            {
                source.Texture = FindTexture(
                    trailRenderer.trailMaterial);
            }

            source.SearchText = searchText;
            source.IsParticle = particle;
            source.IsTrail = renderer is TrailRenderer;
            source.IsLine = renderer is LineRenderer;
            source.Particle = particle
                ? renderer.GetComponent<ParticleSystem>()
                : null;
            source.Trail = renderer as TrailRenderer;
            source.OwnAircraft = IsOwnAircraft(
                renderer.transform,
                ownAircraft);
            source.OwnVisibleEffect =
                source.OwnAircraft &&
                IsOwnVisibleEffect(searchText);
            source.IsKrop = IsKropEffect(searchText);
            source.ColdEffect =
                IsColdEffect(searchText) &&
                !IsHotEffect(searchText);
            source.UseRgbShape = ResolveRgbShape(
                source.Material,
                searchText);
            source.DamageOrMissile = IsDamageOrMissileEffect(
                searchText);
            source.HeatBlur = IsHeatBlurEffect(searchText);
            source.OwnSmoke = source.OwnAircraft &&
                !source.OwnVisibleEffect &&
                ContainsAny(
                    searchText,
                    "smoke",
                    "fire",
                    "flame",
                    "exhaust",
                    "contrail",
                    "airwake",
                    "air wake",
                    "vapor",
                    "dust");
            ApplyClassification(source, false);
            source.BaseAlpha =
                IsHeatHaze(searchText) || source.HeatBlur
                    ? 0.2f
                    : 1f;
        }

        private void ApplyClassification(
            Source source,
            bool heatBlurTooBig)
        {
            source.Excluded = source.OwnSmoke ||
                (source.DamageOrMissile && !_includeDamageSmoke) ||
                heatBlurTooBig;
            source.HideFromScene = source.OwnSmoke ||
                (source.DamageOrMissile && _includeDamageSmoke) ||
                (!source.DamageOrMissile &&
                 !source.OwnSmoke &&
                 !heatBlurTooBig);
            source.MaskEligible =
                !source.Excluded &&
                (!source.OwnAircraft ||
                 source.OwnVisibleEffect) &&
                (!source.DamageOrMissile ||
                 _includeDamageSmoke);
        }

        private void AddUnmatched(Renderer renderer)
        {
            if (_unmatchedNames.Count >= MaxUnmatchedNames)
            {
                return;
            }

            if (renderer == null ||
                string.IsNullOrEmpty(renderer.gameObject.name))
            {
                return;
            }

            _unmatchedNames.Add(renderer.gameObject.name);
        }

        private void UpdateSourceState(
            Source source,
            Camera camera,
            float now)
        {
            Renderer renderer = source.Renderer;
            if (renderer == null)
            {
                source.Alpha = 0f;
                return;
            }

            bool emitting;
            if (source.IsParticle)
            {
                emitting = source.Particle != null &&
                    source.Particle.isPlaying;
            }
            else if (source.IsTrail)
            {
                emitting = source.Trail != null &&
                    source.Trail.emitting &&
                    source.Trail.positionCount > 1;
            }
            else
            {
                emitting = renderer.enabled &&
                    renderer.gameObject.activeInHierarchy;
            }

            if (emitting)
            {
                source.LastActiveTime = now;
                source.Alpha = source.BaseAlpha;
            }
            else
            {
                float age = now - source.LastActiveTime;
                source.Alpha = source.BaseAlpha * (1f -
                    Mathf.Clamp01(age / _fadeOut));
            }

            source.Distance = Vector3.Distance(
                camera.transform.position,
                renderer.bounds.center);
            float halfFovTan = Mathf.Tan(
                camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            source.ScreenSize =
                renderer.bounds.extents.magnitude /
                Mathf.Max(
                    0.1f,
                    source.Distance *
                    Mathf.Max(halfFovTan, 0.001f));
            source.InRange = source.Distance <= MaxRange;
            ApplyClassification(
                source,
                source.HeatBlur &&
                source.ScreenSize > _maxHeatBlurScreenSize);
        }

        private void ApplyVisibility()
        {
            for (int i = 0; i < _sources.Count; i++)
            {
                Source source = _sources[i];
                Renderer renderer = source.Renderer;
                if (renderer == null)
                {
                    continue;
                }

                if (!source.HideFromScene)
                {
                    if (source.HiddenByUs)
                    {
                        RestoreSource(source);
                    }

                    continue;
                }

                if (source.HiddenByUs)
                {
                    continue;
                }

                source.OriginallyForcedOff =
                    renderer.forceRenderingOff;
                if (!source.OriginallyForcedOff)
                {
                    renderer.forceRenderingOff = true;
                    source.HiddenByUs = true;
                }
            }
        }

        private void RestoreVisibility()
        {
            for (int i = 0; i < _sources.Count; i++)
            {
                RestoreSource(_sources[i]);
            }
        }

        private static void RestoreSource(Source source)
        {
            if (source == null || !source.HiddenByUs)
            {
                return;
            }

            Renderer renderer = source.Renderer;
            if (renderer != null)
            {
                renderer.forceRenderingOff =
                    source.OriginallyForcedOff;
            }

            source.HiddenByUs = false;
        }

        private void EnsureMaskTexture(RenderTexture feed)
        {
            if (_maskHighResolution)
            {
                if (_zoom < 3.5f)
                {
                    _maskHighResolution = false;
                }
            }
            else if (_zoom >= 5f)
            {
                _maskHighResolution = true;
            }

            float scale = _maskHighResolution ? 1f : 0.5f;
            int width = Mathf.Max(1, Mathf.RoundToInt(feed.width * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(feed.height * scale));
            if (_maskTexture != null &&
                _maskTexture.width == width &&
                _maskTexture.height == height)
            {
                return;
            }

            ReleaseMaskTexture();
            _maskTexture = new RenderTexture(
                width,
                height,
                0,
                RenderTextureFormat.ARGB32)
            {
                name = "SeeThroughAirframeThermalEffectMask",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            _maskTexture.Create();
        }

        private void ReleaseMaskTexture()
        {
            if (_maskTexture == null)
            {
                return;
            }

            _maskTexture.Release();
            UnityEngine.Object.Destroy(_maskTexture);
            _maskTexture = null;
        }

        private Texture2D GetFallbackTexture()
        {
            if (_fallbackTexture != null)
            {
                return _fallbackTexture;
            }

            const int size = 64;
            _fallbackTexture = new Texture2D(
                size,
                size,
                TextureFormat.RGBA32,
                false)
            {
                name = "SeeThroughAirframeSoftEffectMask",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = 1f - Mathf.SmoothStep(
                        0.2f,
                        1f,
                        distance);
                    pixels[y * size + x] = new Color(
                        1f,
                        1f,
                        1f,
                        Mathf.Clamp01(alpha));
                }
            }

            _fallbackTexture.SetPixels(pixels);
            _fallbackTexture.Apply(false, false);
            return _fallbackTexture;
        }

        private static float GetRangeAlpha(float distance)
        {
            if (distance >= MaxRange)
            {
                return 0f;
            }

            if (distance <= FadeStart)
            {
                return 1f;
            }

            return 1f - Mathf.Clamp01(
                (distance - FadeStart) /
                (MaxRange - FadeStart));
        }

        private static string BuildNameText(Renderer renderer)
        {
            StringBuilder builder = new StringBuilder(96);
            builder.Append(renderer.gameObject.name);
            Transform transform = renderer.transform;
            for (int i = 0; i < 3 && transform.parent != null; i++)
            {
                transform = transform.parent;
                builder.Append(' ');
                builder.Append(transform.name);
            }

            return builder.ToString().ToLowerInvariant();
        }

        private static string BuildSearchText(Renderer renderer)
        {
            StringBuilder builder = new StringBuilder(160);
            builder.Append(BuildNameText(renderer));
            Material material = renderer.sharedMaterial;
            if (material != null)
            {
                builder.Append(' ');
                builder.Append(material.name);
                if (material.shader != null)
                {
                    builder.Append(' ');
                    builder.Append(material.shader.name);
                }
            }

            return builder.ToString().ToLowerInvariant();
        }

        private static bool IsOwnAircraft(
            Transform transform,
            Aircraft ownAircraft)
        {
            if (ownAircraft == null || transform == null)
            {
                return false;
            }

            if (transform == ownAircraft.transform ||
                transform.IsChildOf(ownAircraft.transform))
            {
                return true;
            }

            Unit unit = transform.GetComponentInParent<Unit>();
            return unit == ownAircraft;
        }

        private static bool IsOwnVisibleEffect(string searchText)
        {
            return searchText.IndexOf(
                       "afterburn",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "heat_haze",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "heat haze",
                       StringComparison.Ordinal) >= 0;
        }

        private static bool IsHeatHaze(string searchText)
        {
            return searchText.IndexOf(
                       "heat_haze",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "heat haze",
                       StringComparison.Ordinal) >= 0;
        }

        private static bool IsKropEffect(string searchText)
        {
            return searchText.IndexOf(
                       "krop",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "_contrail",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "contrail",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "airwake",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "air wake",
                       StringComparison.Ordinal) >= 0;
        }

        private static bool ResolveRgbShape(
            Material material,
            string searchText)
        {
            if (material != null)
            {
                if (material.HasProperty("_Blend"))
                {
                    float blend = material.GetFloat("_Blend");
                    if (blend >= 1.5f && blend < 2.5f)
                    {
                        return true;
                    }

                    if (blend >= -0.5f && blend < 0.5f)
                    {
                        return false;
                    }
                }

                if (material.HasProperty("_SrcBlend") &&
                    material.HasProperty("_DstBlend"))
                {
                    int sourceBlend =
                        Mathf.RoundToInt(material.GetFloat("_SrcBlend"));
                    int destinationBlend =
                        Mathf.RoundToInt(material.GetFloat("_DstBlend"));
                    if ((sourceBlend == 1 && destinationBlend == 1) ||
                        (sourceBlend == 5 && destinationBlend == 1))
                    {
                        return true;
                    }

                    if (sourceBlend == 5 &&
                        destinationBlend == 10)
                    {
                        return false;
                    }
                }

                string shaderName = material.shader != null
                    ? material.shader.name.ToLowerInvariant()
                    : string.Empty;
                if (shaderName.IndexOf(
                        "additive",
                        StringComparison.Ordinal) >= 0)
                {
                    return true;
                }

                if (shaderName.IndexOf(
                        "alpha",
                        StringComparison.Ordinal) >= 0)
                {
                    return false;
                }
            }

            if (ContainsAny(
                    searchText,
                    "flame",
                    "fireball",
                    "afterburn",
                    "heat_haze",
                    "heat haze",
                    "fire"))
            {
                return true;
            }

            return false;
        }

        private static bool IsDamageOrMissileEffect(string searchText)
        {
            return ContainsAny(
                searchText,
                "damage",
                "damaged",
                "missile",
                "rocket",
                "warhead",
                "explosion",
                "flare",
                "chaff",
                "debris",
                "airfire",
                "air_fire",
                "air fire",
                "enginefire",
                "engine_fire",
                "engine fire",
                "fire_ammo",
                "fire_med",
                "fire_ufo",
                "smoulder",
                "smolder",
                "fireball",
                "flarestack",
                "destroyed",
                "rubble",
                "pillbox",
                "wreck",
                "wreckage",
                "fragment",
                "smoketrail",
                "missiletrail");
        }

        private static bool IsHeatBlurEffect(string searchText)
        {
            return searchText.IndexOf(
                       "heatblur",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "heat_blur",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "heat blur",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "heatdistortion",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "heat_distortion",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "heat distortion",
                       StringComparison.Ordinal) >= 0;
        }

        private static bool ContainsAny(
            string value,
            params string[] terms)
        {
            for (int i = 0; i < terms.Length; i++)
            {
                if (value.IndexOf(
                        terms[i],
                        StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsColdEffect(string searchText)
        {
            return searchText.IndexOf(
                       "wingtip",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "vortex",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "vapor",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "vapour",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "condensation",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "airwake",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "air wake",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "contrail",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "smoke",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "dust",
                       StringComparison.Ordinal) >= 0;
        }

        private static bool IsHotEffect(string searchText)
        {
            return searchText.IndexOf(
                       "afterburn",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "flame",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "fireball",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "fire",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "burn",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "exhaust",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "heat",
                       StringComparison.Ordinal) >= 0 ||
                   searchText.IndexOf(
                       "haze",
                       StringComparison.Ordinal) >= 0;
        }

        private static bool ContainsMeshEffectTerm(string value)
        {
            // Only dedicated effect meshes belong in the mask. Aircraft
            // damage parts and missile bodies often use materials named
            // "smoke", "fire", or "flame"; collecting those hid the part
            // and drew its hull as a huge thermal blob.
            return value.IndexOf(
                       "contrail",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "airwake",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "air wake",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "afterburn",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "heat_haze",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "heat haze",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "krop",
                       StringComparison.Ordinal) >= 0;
        }

        private static bool ContainsEffectTerm(string value)
        {
            return value.IndexOf(
                       "contrail",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "airwake",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "air wake",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "vapor",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "vapour",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "condensation",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "wingtip",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "vortex",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "smoke",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "exhaust",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "afterburn",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "flame",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "fireball",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "fire",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "heat",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "haze",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "dust",
                       StringComparison.Ordinal) >= 0 ||
                   value.IndexOf(
                       "krop",
                       StringComparison.Ordinal) >= 0;
        }

        private static Texture FindTexture(Material source)
        {
            if (source == null)
            {
                return null;
            }

            if (source.mainTexture != null &&
                source.mainTexture != Texture2D.whiteTexture)
            {
                return source.mainTexture;
            }

            string[] preferred =
            {
                "_MainTex",
                "_BaseMap",
                "_BaseColorMap",
                "_Albedo",
                "_EmissionMap"
            };
            for (int i = 0; i < preferred.Length; i++)
            {
                Texture texture = source.GetTexture(preferred[i]);
                if (texture != null)
                {
                    return texture;
                }
            }

            string[] names = source.GetTexturePropertyNames();
            for (int i = 0; i < names.Length; i++)
            {
                string propertyName = names[i].ToLowerInvariant();
                if (propertyName.IndexOf(
                        "normal",
                        StringComparison.Ordinal) >= 0 ||
                    propertyName.IndexOf(
                        "bump",
                        StringComparison.Ordinal) >= 0)
                {
                    continue;
                }

                Texture texture = source.GetTexture(names[i]);
                if (texture != null)
                {
                    return texture;
                }
            }

            return null;
        }

        private void AppendDetails(
            StringBuilder builder,
            int limit,
            bool shape)
        {
            HashSet<string> seen = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            int shown = 0;
            for (int i = 0; i < _sources.Count && shown < limit; i++)
            {
                Source source = _sources[i];
                if (source.Renderer == null || source.Excluded)
                {
                    continue;
                }

                string name = source.Renderer.gameObject.name;
                if (!seen.Add(name))
                {
                    continue;
                }

                if (shown > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(name)
                    .Append('=');
                if (shape)
                {
                    builder.Append(source.UseRgbShape ? "R" : "A");
                }
                else
                {
                    builder.Append(source.Texture != null
                        ? source.Texture.name
                        : "fallback");
                }

                shown++;
            }
        }

        private void AppendNames(
            StringBuilder builder,
            bool maskOnly,
            int limit)
        {
            HashSet<string> seen = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            int shown = 0;
            for (int i = 0; i < _sources.Count && shown < limit; i++)
            {
                Source source = _sources[i];
                if (source.Renderer == null)
                {
                    continue;
                }

                if (maskOnly &&
                    (!source.MaskEligible || source.Alpha <= 0.01f))
                {
                    continue;
                }

                if (!seen.Add(source.Renderer.gameObject.name))
                {
                    continue;
                }

                if (shown > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(source.Renderer.gameObject.name);
                shown++;
            }
        }
    }
}
