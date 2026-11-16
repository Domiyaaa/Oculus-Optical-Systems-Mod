using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeeThroughAirframe
{
    internal sealed class IrSilhouetteMaskRenderer
    {
        private const float RendererRefreshInterval = 1.5f;
        private const int AlphaBuckets = 24;

        private readonly List<Unit> _units = new List<Unit>();
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<Renderer> _candidateRenderers =
            new List<Renderer>();
        private readonly HashSet<Renderer> _rendererSet =
            new HashSet<Renderer>();
        private readonly Dictionary<Renderer, Unit> _unitByRenderer =
            new Dictionary<Renderer, Unit>();
        private readonly Material[] _fadeMaterials =
            new Material[AlphaBuckets];
        private readonly CommandBuffer _commandBuffer =
            new CommandBuffer();

        private Shader _shader;
        private Material _material;
        private RenderTexture _texture;
        private Camera _camera;
        private float _fadeStart;
        private float _fadeEnd;
        private float _nextRendererRefresh;
        private string _signature = string.Empty;
        private bool _active;

        public Texture Texture => _texture;
        public bool IsActive => _active;
        public int RendererCount => _renderers.Count;

        public void Ensure(Shader shader)
        {
            if (shader == null)
            {
                DisposeMaterial();
                _shader = null;
                return;
            }

            if (_shader == shader && _material != null)
            {
                return;
            }

            DisposeMaterial();
            _shader = shader;
            _material = new Material(shader)
            {
                name = "PilotVisionIrSilhouetteMask",
                hideFlags = HideFlags.DontSave
            };
        }

        public void Update(
            Camera camera,
            RenderTexture feedTexture,
            float resolutionScale,
            List<Unit> units,
            float fadeStart,
            float fadeEnd,
            bool enabled)
        {
            _camera = camera;
            _fadeStart = Mathf.Max(0f, fadeStart);
            _fadeEnd = Mathf.Max(_fadeStart + 1f, fadeEnd);

            EnsureTexture(feedTexture, resolutionScale);

            if (!enabled ||
                camera == null ||
                feedTexture == null ||
                _material == null ||
                _texture == null ||
                units == null ||
                units.Count == 0)
            {
                _active = false;
                _units.Clear();
                _renderers.Clear();
                _candidateRenderers.Clear();
                _rendererSet.Clear();
                _unitByRenderer.Clear();
                _signature = string.Empty;
                return;
            }

            string signature = BuildSignature(units);
            if (!string.Equals(signature, _signature, StringComparison.Ordinal))
            {
                _signature = signature;
                _units.Clear();
                _units.AddRange(units);
                RebuildRenderers();
                _nextRendererRefresh =
                    Time.unscaledTime + RendererRefreshInterval;
            }
            else if (Time.unscaledTime >= _nextRendererRefresh)
            {
                _nextRendererRefresh =
                    Time.unscaledTime + RendererRefreshInterval;
                RebuildRenderers();
            }

            _active = _renderers.Count > 0;
        }

        public void SetActive(bool active)
        {
            _active = active;
        }

        public void Render()
        {
            if (!_active ||
                _camera == null ||
                _texture == null ||
                _material == null ||
                _renderers.Count == 0)
            {
                return;
            }

            Matrix4x4 maskViewProjection =
                GL.GetGPUProjectionMatrix(_camera.projectionMatrix, true) *
                _camera.worldToCameraMatrix;
            Shader.SetGlobalMatrix(
                PilotVisionGlobals.TargetMaskVP,
                maskViewProjection);
            _material.SetMatrix(
                PilotVisionGlobals.TargetMaskVP,
                maskViewProjection);

            EnsureFadeMaterials();
            _commandBuffer.Clear();
            _commandBuffer.SetRenderTarget(_texture);
            _commandBuffer.ClearRenderTarget(true, true, Color.black, 1f);
            Vector3 cameraPosition = _camera.transform.position;
            for (int i = 0; i < _renderers.Count; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null ||
                    !renderer.enabled ||
                    !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                float alpha = 1f;
                Unit unit;
                if (_unitByRenderer.TryGetValue(renderer, out unit) &&
                    unit != null)
                {
                    float distance = Vector3.Distance(
                        cameraPosition,
                        unit.transform.position);
                    alpha = 1f - Mathf.SmoothStep(
                        _fadeStart,
                        _fadeEnd,
                        distance);
                }

                if (alpha <= 0.01f)
                {
                    continue;
                }

                int bucket = Mathf.Clamp(
                    Mathf.RoundToInt(
                        alpha * (_fadeMaterials.Length - 1)),
                    0,
                    _fadeMaterials.Length - 1);
                Material maskMaterial = _fadeMaterials[bucket] != null
                    ? _fadeMaterials[bucket]
                    : _material;
                int submeshes = renderer.sharedMaterials != null
                    ? renderer.sharedMaterials.Length
                    : 0;
                for (int submesh = 0; submesh < submeshes; submesh++)
                {
                    _commandBuffer.DrawRenderer(
                        renderer,
                        maskMaterial,
                        submesh,
                        0);
                }
            }

            Graphics.ExecuteCommandBuffer(_commandBuffer);
        }

        public void Dispose()
        {
            ReleaseTexture();
            DisposeMaterial();
            _units.Clear();
            _renderers.Clear();
            _candidateRenderers.Clear();
            _rendererSet.Clear();
            _unitByRenderer.Clear();
            _signature = string.Empty;
            _active = false;
            _camera = null;
        }

        private void RebuildRenderers()
        {
            _renderers.Clear();
            _candidateRenderers.Clear();
            _rendererSet.Clear();
            _unitByRenderer.Clear();

            for (int i = 0; i < _units.Count; i++)
            {
                Unit unit = _units[i];
                if (unit == null)
                {
                    continue;
                }

                Renderer[] found =
                    unit.GetComponentsInChildren<Renderer>(true);
                for (int j = 0; j < found.Length; j++)
                {
                    Renderer renderer = found[j];
                    if (renderer == null ||
                        (!(renderer is MeshRenderer) &&
                         !(renderer is SkinnedMeshRenderer)))
                    {
                        continue;
                    }

                    if (renderer.shadowCastingMode ==
                        ShadowCastingMode.ShadowsOnly)
                    {
                        continue;
                    }

                    if (_rendererSet.Add(renderer))
                    {
                        _candidateRenderers.Add(renderer);
                        _unitByRenderer[renderer] = unit;
                    }
                }
            }

            for (int i = 0; i < _candidateRenderers.Count; i++)
            {
                Renderer renderer = _candidateRenderers[i];
                int layer = renderer.gameObject.layer;
                if (layer == OwnAircraftIsolation.PanelLayer ||
                    layer == OwnAircraftIsolation.FeedLayer)
                {
                    continue;
                }

                _renderers.Add(renderer);
            }
        }

        private void EnsureTexture(
            RenderTexture feedTexture,
            float resolutionScale)
        {
            if (feedTexture == null)
            {
                ReleaseTexture();
                return;
            }

            float scale = Mathf.Clamp(resolutionScale, 0.25f, 1f);
            int width = Mathf.Max(
                1,
                Mathf.RoundToInt(feedTexture.width * scale));
            int height = Mathf.Max(
                1,
                Mathf.RoundToInt(feedTexture.height * scale));
            if (_texture != null &&
                _texture.width == width &&
                _texture.height == height)
            {
                return;
            }

            ReleaseTexture();
            _texture = new RenderTexture(
                width,
                height,
                0,
                RenderTextureFormat.ARGB32)
            {
                name = "PilotVisionIrSilhouetteMask",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            _texture.Create();
        }

        private void ReleaseTexture()
        {
            if (_texture == null)
            {
                return;
            }

            _texture.Release();
            UnityEngine.Object.Destroy(_texture);
            _texture = null;
        }

        private void DisposeMaterial()
        {
            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
                _material = null;
            }

            for (int i = 0; i < _fadeMaterials.Length; i++)
            {
                if (_fadeMaterials[i] != null)
                {
                    UnityEngine.Object.Destroy(_fadeMaterials[i]);
                    _fadeMaterials[i] = null;
                }
            }
        }

        private void EnsureFadeMaterials()
        {
            if (_shader == null)
            {
                return;
            }

            for (int i = 0; i < _fadeMaterials.Length; i++)
            {
                Material material = _fadeMaterials[i];
                if (material != null && material.shader == _shader)
                {
                    continue;
                }

                if (material != null)
                {
                    UnityEngine.Object.Destroy(material);
                }

                material = new Material(_shader)
                {
                    name = "PilotVisionIrSilhouetteFade" + i,
                    hideFlags = HideFlags.DontSave
                };
                material.SetFloat(
                    "_MaskAlpha",
                    (i + 1f) / _fadeMaterials.Length);
                _fadeMaterials[i] = material;
            }
        }

        private static string BuildSignature(List<Unit> units)
        {
            StringBuilder builder = new StringBuilder(64);
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (unit == null)
                {
                    continue;
                }

                builder.Append(unit.persistentID.ToString());
                builder.Append('|');
            }

            return builder.ToString();
        }
    }
}
