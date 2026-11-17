using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeeThroughAirframe
{
    internal sealed class TargetMaskRenderer
    {
        private const float RendererRefreshInterval = 0.2f;

        private readonly List<Unit> _silhouetteUnits = new List<Unit>();
        private readonly List<Unit> _contourUnits = new List<Unit>();
        private readonly List<Renderer> _silhouetteRenderers =
            new List<Renderer>();
        private readonly List<Renderer> _contourRenderers =
            new List<Renderer>();
        private readonly List<Renderer> _unitRenderers =
            new List<Renderer>();
        private readonly HashSet<Renderer> _rendererSet =
            new HashSet<Renderer>();
        private readonly CommandBuffer _commandBuffer =
            new CommandBuffer();

        private Shader _shader;
        private Material _fillMaterial;
        private Material _outlineMaterial;
        private RenderTexture _texture;
        private Camera _camera;
        private float _nextRendererRefresh;
        private string _signature = string.Empty;
        private bool _active;
        private bool _drawLogged;

        public Texture Texture => _texture;
        public bool IsActive => _active;
        public int SilhouetteRendererCount => _silhouetteRenderers.Count;
        public int ContourRendererCount => _contourRenderers.Count;
        public int SilhouetteDrawn { get; private set; }
        public int ContourDrawn { get; private set; }
        public Action<string> Log { get; set; }
        public bool ActiveLodOnly { get; set; } = true;

        public TargetMaskRenderer()
        {
            _commandBuffer.name = "PilotVisionTargetMask";
        }

        public void Ensure(Shader shader)
        {
            if (shader == null)
            {
                DisposeMaterials();
                _shader = null;
                return;
            }

            if (_shader == shader &&
                _fillMaterial != null &&
                _outlineMaterial != null)
            {
                return;
            }

            DisposeMaterials();
            _shader = shader;
            _fillMaterial = new Material(shader)
            {
                name = "PilotVisionTargetMaskFill",
                hideFlags = HideFlags.DontSave
            };
            _fillMaterial.SetFloat("_MaskFill", 1f);
            _fillMaterial.SetFloat("_MaskOutline", 0f);

            _outlineMaterial = new Material(shader)
            {
                name = "PilotVisionTargetMaskOutline",
                hideFlags = HideFlags.DontSave
            };
            _outlineMaterial.SetFloat("_MaskFill", 0f);
            _outlineMaterial.SetFloat("_MaskOutline", 1f);
        }

        public void Update(
            Camera camera,
            RenderTexture feedTexture,
            float resolutionScale,
            List<Unit> silhouetteUnits,
            List<Unit> contourUnits,
            bool enabled)
        {
            _camera = camera;
            EnsureTexture(feedTexture, resolutionScale);

            _silhouetteUnits.Clear();
            if (silhouetteUnits != null)
            {
                _silhouetteUnits.AddRange(silhouetteUnits);
            }

            _contourUnits.Clear();
            if (contourUnits != null)
            {
                _contourUnits.AddRange(contourUnits);
            }

            if (!enabled ||
                camera == null ||
                feedTexture == null ||
                _texture == null ||
                _fillMaterial == null ||
                _outlineMaterial == null)
            {
                _active = false;
                _silhouetteRenderers.Clear();
                _contourRenderers.Clear();
                _signature = string.Empty;
                SilhouetteDrawn = 0;
                ContourDrawn = 0;
                return;
            }

            string signature = BuildSignature();
            if (!string.Equals(signature, _signature, StringComparison.Ordinal) ||
                Time.unscaledTime >= _nextRendererRefresh)
            {
                _signature = signature;
                _nextRendererRefresh =
                    Time.unscaledTime + RendererRefreshInterval;
                RebuildRenderers();
            }

            _active = _silhouetteRenderers.Count > 0 ||
                      _contourRenderers.Count > 0;
        }

        // Called once per feed frame. Unit membership changes on the slower
        // collection rate, but LOD/culling changes need a periodic rebuild so
        // the mask does not keep stale renderers while units are moving.
        public void RefreshRenderersIfDue()
        {
            if (Time.unscaledTime < _nextRendererRefresh)
            {
                return;
            }

            _nextRendererRefresh =
                Time.unscaledTime + RendererRefreshInterval;
            RebuildRenderers();
            _active = _silhouetteRenderers.Count > 0 ||
                      _contourRenderers.Count > 0;
        }

        public void SetActive(bool active)
        {
            _active = active;
            if (!active)
            {
                SilhouetteDrawn = 0;
                ContourDrawn = 0;
                _silhouetteUnits.Clear();
                _contourUnits.Clear();
                _silhouetteRenderers.Clear();
                _contourRenderers.Clear();
                _rendererSet.Clear();
                _signature = string.Empty;
            }
        }

        public void Render(ScriptableRenderContext context)
        {
            if (!_active ||
                _camera == null ||
                _texture == null ||
                _fillMaterial == null ||
                _outlineMaterial == null)
            {
                return;
            }

            Matrix4x4 maskViewProjection =
                GL.GetGPUProjectionMatrix(_camera.projectionMatrix, true) *
                _camera.worldToCameraMatrix;
            Shader.SetGlobalMatrix(
                PilotVisionGlobals.TargetMaskVP,
                maskViewProjection);
            _fillMaterial.SetMatrix(
                PilotVisionGlobals.TargetMaskVP,
                maskViewProjection);
            _outlineMaterial.SetMatrix(
                PilotVisionGlobals.TargetMaskVP,
                maskViewProjection);

            SilhouetteDrawn = 0;
            ContourDrawn = 0;
            int silhouetteDrawn = 0;
            int contourDrawn = 0;
            _commandBuffer.Clear();
            _commandBuffer.SetRenderTarget(_texture);
            _commandBuffer.ClearRenderTarget(true, true, Color.black, 1f);
            DrawList(
                _silhouetteRenderers,
                _fillMaterial,
                ref silhouetteDrawn);
            DrawList(
                _contourRenderers,
                _outlineMaterial,
                ref contourDrawn);
            SilhouetteDrawn = silhouetteDrawn;
            ContourDrawn = contourDrawn;

            context.ExecuteCommandBuffer(_commandBuffer);
            _active = SilhouetteDrawn > 0 || ContourDrawn > 0;

            if ((SilhouetteDrawn > 0 || ContourDrawn > 0) && !_drawLogged)
            {
                _drawLogged = true;
                Log?.Invoke(
                    "Target mask rendered: silhouette=" + SilhouetteDrawn +
                    " contour=" + ContourDrawn +
                    " size=" + _texture.width + "x" + _texture.height);
            }
        }

        public void Dispose()
        {
            ReleaseTexture();
            DisposeMaterials();
            _silhouetteUnits.Clear();
            _contourUnits.Clear();
            _silhouetteRenderers.Clear();
            _contourRenderers.Clear();
            _rendererSet.Clear();
            _signature = string.Empty;
            _active = false;
            _camera = null;
        }

        private void RebuildRenderers()
        {
            _silhouetteRenderers.Clear();
            _contourRenderers.Clear();
            _rendererSet.Clear();
            AddRenderers(_silhouetteUnits, _silhouetteRenderers);
            _rendererSet.Clear();
            AddRenderers(_contourUnits, _contourRenderers);
        }

        private void AddRenderers(
            List<Unit> units,
            List<Renderer> destination)
        {
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (unit == null)
                {
                    continue;
                }

                _unitRenderers.Clear();
                Renderer[] found =
                    unit.GetComponentsInChildren<Renderer>(true);
                bool anyActive = false;
                for (int j = 0; j < found.Length; j++)
                {
                    Renderer renderer = found[j];
                    if (!IsMaskRenderer(renderer))
                    {
                        continue;
                    }

                    _unitRenderers.Add(renderer);
                    if (renderer.enabled &&
                        renderer.gameObject.activeInHierarchy)
                    {
                        anyActive = true;
                    }
                }

                for (int j = 0; j < _unitRenderers.Count; j++)
                {
                    Renderer renderer = _unitRenderers[j];
                    if (ActiveLodOnly &&
                        anyActive &&
                        (!renderer.enabled ||
                         !renderer.gameObject.activeInHierarchy))
                    {
                        continue;
                    }

                    if (_rendererSet.Add(renderer))
                    {
                        destination.Add(renderer);
                    }
                }
            }
        }

        private static bool IsMaskRenderer(Renderer renderer)
        {
            if (renderer == null ||
                (!(renderer is MeshRenderer) &&
                 !(renderer is SkinnedMeshRenderer)) ||
                renderer.shadowCastingMode ==
                ShadowCastingMode.ShadowsOnly)
            {
                return false;
            }

            int layer = renderer.gameObject.layer;
            return layer != OwnAircraftIsolation.PanelLayer &&
                   layer != OwnAircraftIsolation.FeedLayer;
        }

        private void DrawList(
            List<Renderer> renderers,
            Material material,
            ref int drawn)
        {
            for (int i = 0; i < renderers.Count; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                int submeshes = renderer.sharedMaterials != null
                    ? renderer.sharedMaterials.Length
                    : 0;
                if (submeshes <= 0)
                {
                    continue;
                }

                for (int submesh = 0; submesh < submeshes; submesh++)
                {
                    _commandBuffer.DrawRenderer(
                        renderer,
                        material,
                        submesh,
                        0);
                }

                drawn++;
            }
        }

        private string BuildSignature()
        {
            StringBuilder builder = new StringBuilder(128);
            builder.Append("S");
            for (int i = 0; i < _silhouetteUnits.Count; i++)
            {
                Unit unit = _silhouetteUnits[i];
                if (unit != null)
                {
                    builder.Append(unit.persistentID.Id);
                    builder.Append('|');
                }
            }

            builder.Append("C");
            for (int i = 0; i < _contourUnits.Count; i++)
            {
                Unit unit = _contourUnits[i];
                if (unit != null)
                {
                    builder.Append(unit.persistentID.Id);
                    builder.Append('|');
                }
            }

            return builder.ToString();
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

            float scale = Mathf.Clamp(resolutionScale, 0.5f, 1f);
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
                name = "PilotVisionTargetMask",
                filterMode = FilterMode.Point,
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

        private void DisposeMaterials()
        {
            if (_fillMaterial != null)
            {
                UnityEngine.Object.Destroy(_fillMaterial);
                _fillMaterial = null;
            }

            if (_outlineMaterial != null)
            {
                UnityEngine.Object.Destroy(_outlineMaterial);
                _outlineMaterial = null;
            }
        }
    }
}
