using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeeThroughAirframe
{
    internal sealed class TargetContourRenderer
    {
        private const float CollectInterval = 0.35f;
        private const float RendererRefreshInterval = 1.5f;
        private const float HistoryClearGrace = 0.75f;

        private sealed class Candidate
        {
            public Unit Unit;
            public float Distance;
        }

        private readonly List<Unit> _units = new List<Unit>();
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<Candidate> _candidates = new List<Candidate>();
        private readonly HashSet<PersistentID> _candidateIds = new HashSet<PersistentID>();
        private readonly List<Unit> _contourHistory = new List<Unit>();
        private readonly HashSet<PersistentID> _contourHistoryIds = new HashSet<PersistentID>();
        private readonly HashSet<Renderer> _rendererSet = new HashSet<Renderer>();
        private readonly List<Renderer> _candidateRenderers = new List<Renderer>();
        private readonly CommandBuffer _commandBuffer = new CommandBuffer();

        private Shader _shader;
        private Material _material;
        private RenderTexture _texture;
        private Camera _camera;
        private Aircraft _historyAircraft;
        private Unit _selectedTarget;
        private bool _active;
        private bool _renderLogged;
        private bool _drawWarningLogged;
        private bool _cullingFallbackLogged;
        private float _nextCollect;
        private float _nextRendererRefresh;
        private float _targetListEmptySince = -1f;
        private int _lastTargetListCount;
        private string _signature = string.Empty;
        private string _lastDiagnosticSignature = string.Empty;

        public Action<string> Log { get; set; }
        public Action<string> Warning { get; set; }

        public TargetContourRenderer()
        {
            _commandBuffer.name = "PilotVisionTargetMask";
        }

        public RenderTexture Texture => _texture;
        public bool IsActive => _active && _texture != null && _renderers.Count > 0;

        public void Ensure(Shader shader)
        {
            if (_shader != shader)
            {
                _shader = shader;
                DisposeMaterial();
            }

            if (_shader != null && _material == null)
            {
                _material = new Material(_shader)
                {
                    name = "PilotVisionTargetMaskMaterial",
                    hideFlags = HideFlags.DontSave
                };
            }
        }

        public void UpdateMask(
            Aircraft localAircraft,
            Camera flirCamera,
            RenderTexture feedTexture,
            float resolutionScale,
            bool styleContour,
            TargetContourScope overlayScope,
            bool enemiesOnly,
            float maxRange,
            int maxContourTargets,
            bool keepPreviousContours,
            Unit selectedTargetOverride = null)
        {
            EnsureTexture(feedTexture, resolutionScale);
            _camera = flirCamera;

            bool wanted =
                localAircraft != null &&
                flirCamera != null &&
                _material != null &&
                _texture != null &&
                overlayScope != TargetContourScope.Off;

            if (!wanted)
            {
                _active = false;
                if (styleContour && _material == null && Warning != null)
                {
                    Warning("Contour: target mask material is unavailable.");
                }

                return;
            }

            if (Time.unscaledTime >= _nextCollect)
            {
                _nextCollect = Time.unscaledTime + CollectInterval;
                Collect(
                    localAircraft,
                    flirCamera,
                    overlayScope,
                    enemiesOnly,
                    maxRange,
                    maxContourTargets,
                    keepPreviousContours,
                    selectedTargetOverride);
            }

            if (Time.unscaledTime >= _nextRendererRefresh)
            {
                _nextRendererRefresh = Time.unscaledTime + RendererRefreshInterval;
                RebuildRenderers();
            }

            _active = _renderers.Count > 0;
            string selected = _selectedTarget != null
                ? _selectedTarget.unitName + "#" + _selectedTarget.persistentID
                : "none";
            string diagnostic =
                "scope=" + overlayScope +
                " target=" + selected +
                " targetList=" + _lastTargetListCount +
                " history=" + _contourHistory.Count +
                " candidates=" + _units.Count +
                " renderers=" + _renderers.Count +
                " active=" + _active +
                " style=" + (styleContour ? "Contour" : "other") +
                " texture=" + (_texture != null
                    ? _texture.width + "x" + _texture.height
                    : "null") +
                " material=" + (_material != null);
            if (diagnostic != _lastDiagnosticSignature)
            {
                _lastDiagnosticSignature = diagnostic;
                _renderLogged = false;
                _drawWarningLogged = false;
                _cullingFallbackLogged = false;
                if (Log != null)
                {
                    Log("Contour: " + diagnostic);
                }
            }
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

            _commandBuffer.Clear();
            _commandBuffer.SetRenderTarget(_texture);
            _commandBuffer.ClearRenderTarget(true, true, Color.black, 1f);

            int drawn = 0;
            for (int i = 0; i < _renderers.Count; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null ||
                    !renderer.enabled ||
                    !renderer.gameObject.activeInHierarchy)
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
                        _material,
                        submesh,
                        0);
                }

                drawn++;
            }

            if (drawn > 0)
            {
                Graphics.ExecuteCommandBuffer(_commandBuffer);
                if (!_renderLogged)
                {
                    _renderLogged = true;
                    if (Log != null)
                    {
                        Log(
                            "Contour mask rendered: renderers=" + drawn +
                            " size=" + _texture.width + "x" + _texture.height);
                    }
                }
            }
            else if (!_drawWarningLogged)
            {
                _drawWarningLogged = true;
                if (Warning != null)
                {
                    Warning("Contour mask: no renderers were drawn.");
                }
            }
        }

        public void Dispose()
        {
            ReleaseTexture();
            DisposeMaterial();
            _units.Clear();
            _renderers.Clear();
            _candidates.Clear();
            _candidateIds.Clear();
            _contourHistory.Clear();
            _contourHistoryIds.Clear();
            _candidateRenderers.Clear();
            _rendererSet.Clear();
            _shader = null;
            _camera = null;
            _historyAircraft = null;
            _active = false;

            try
            {
                _commandBuffer.Release();
            }
            catch
            {
            }
        }

        private void Collect(
            Aircraft localAircraft,
            Camera flirCamera,
            TargetContourScope overlayScope,
            bool enemiesOnly,
            float maxRange,
            int maxContourTargets,
            bool keepPreviousContours,
            Unit selectedTargetOverride)
        {
            _candidates.Clear();
            _candidateIds.Clear();

            if (_historyAircraft != localAircraft)
            {
                _historyAircraft = localAircraft;
                ClearContourHistory();
            }

            List<Unit> targets = localAircraft.weaponManager != null
                ? localAircraft.weaponManager.GetTargetList()
                : null;
            _lastTargetListCount = targets != null ? targets.Count : 0;
            _selectedTarget = selectedTargetOverride != null &&
                              !selectedTargetOverride.disabled
                ? selectedTargetOverride
                : (targets != null && targets.Count > 0
                    ? targets[0]
                    : null);

            UpdateContourHistory(
                targets,
                localAircraft,
                maxContourTargets,
                keepPreviousContours);

            bool selectedOnly =
                overlayScope == TargetContourScope.SelectedTarget;
            bool useTargetList =
                overlayScope == TargetContourScope.TargetList ||
                overlayScope == TargetContourScope.AllKnown;
            bool useTracking =
                overlayScope == TargetContourScope.AllKnown;

            if (selectedOnly)
            {
                if (_selectedTarget != null)
                {
                    AddUnit(
                        _selectedTarget,
                        localAircraft,
                        flirCamera,
                        enemiesOnly,
                        maxRange);
                }
            }
            else if (useTargetList && targets != null)
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    AddUnit(
                        targets[i],
                        localAircraft,
                        flirCamera,
                        enemiesOnly,
                        maxRange);
                }

                if (selectedTargetOverride != null)
                {
                    AddUnit(
                        selectedTargetOverride,
                        localAircraft,
                        flirCamera,
                        enemiesOnly,
                        maxRange);
                }
            }

            if (useTracking)
            {
                FactionHQ hq = localAircraft.NetworkHQ;
                if (hq != null)
                {
                    foreach (KeyValuePair<PersistentID, TrackingInfo> entry in hq.trackingDatabase)
                    {
                        TrackingInfo info = entry.Value;
                        if (info == null)
                        {
                            continue;
                        }

                        Unit unit;
                        if (info.TryGetUnit(out unit) &&
                            unit != null &&
                            info.Observed())
                        {
                            AddUnit(
                                unit,
                                localAircraft,
                                flirCamera,
                                enemiesOnly,
                                maxRange);
                        }
                    }
                }
            }

            if (keepPreviousContours && overlayScope != TargetContourScope.Off)
            {
                for (int i = 0; i < _contourHistory.Count; i++)
                {
                    AddUnit(
                        _contourHistory[i],
                        localAircraft,
                        flirCamera,
                        enemiesOnly,
                        maxRange);
                }
            }

            _candidates.Sort(CompareCandidates);

            int limit = Mathf.Clamp(maxContourTargets, 1, 64);
            _units.Clear();
            for (int i = 0; i < _candidates.Count && _units.Count < limit; i++)
            {
                _units.Add(_candidates[i].Unit);
            }

            string signature = BuildSignature();
            if (signature != _signature)
            {
                _signature = signature;
                RebuildRenderers();
            }
        }

        private void UpdateContourHistory(
            List<Unit> targets,
            Aircraft localAircraft,
            int maxContourTargets,
            bool keepPreviousContours)
        {
            if (!keepPreviousContours)
            {
                ClearContourHistory();
                return;
            }

            if (targets == null || targets.Count == 0)
            {
                if (_targetListEmptySince < 0f)
                {
                    _targetListEmptySince = Time.unscaledTime;
                }
                else if (Time.unscaledTime - _targetListEmptySince >= HistoryClearGrace)
                {
                    ClearContourHistory();
                }
            }
            else
            {
                _targetListEmptySince = -1f;
                for (int i = 0; i < targets.Count; i++)
                {
                    AddToContourHistory(targets[i], localAircraft);
                }
            }

            int limit = Mathf.Clamp(maxContourTargets, 1, 64);
            for (int i = _contourHistory.Count - 1; i >= 0; i--)
            {
                Unit unit = _contourHistory[i];
                if (unit == null ||
                    unit == localAircraft ||
                    unit.disabled ||
                    unit.transform == null)
                {
                    _contourHistory.RemoveAt(i);
                }
            }

            while (_contourHistory.Count > limit)
            {
                _contourHistory.RemoveAt(0);
            }

            _contourHistoryIds.Clear();
            for (int i = 0; i < _contourHistory.Count; i++)
            {
                _contourHistoryIds.Add(_contourHistory[i].persistentID);
            }
        }

        private void AddToContourHistory(Unit unit, Aircraft localAircraft)
        {
            if (unit == null ||
                unit == localAircraft ||
                unit.disabled ||
                unit.transform == null)
            {
                return;
            }

            PersistentID id = unit.persistentID;
            if (_contourHistoryIds.Add(id))
            {
                _contourHistory.Add(unit);
            }
        }

        private void ClearContourHistory()
        {
            _contourHistory.Clear();
            _contourHistoryIds.Clear();
            _targetListEmptySince = -1f;
        }

        private void AddUnit(
            Unit unit,
            Aircraft localAircraft,
            Camera flirCamera,
            bool enemiesOnly,
            float maxRange)
        {
            if (unit == null ||
                unit == localAircraft ||
                unit.disabled ||
                unit.transform == null)
            {
                return;
            }

            if (enemiesOnly &&
                unit.NetworkHQ != null &&
                unit.NetworkHQ == localAircraft.NetworkHQ)
            {
                return;
            }

            if (_candidateIds.Contains(unit.persistentID))
            {
                return;
            }

            float distance = Vector3.Distance(
                flirCamera.transform.position,
                unit.transform.position);
            if (distance > maxRange)
            {
                return;
            }

            _candidateIds.Add(unit.persistentID);
            _candidates.Add(new Candidate
            {
                Unit = unit,
                Distance = distance
            });
        }

        private string BuildSignature()
        {
            if (_units.Count == 0)
            {
                return string.Empty;
            }

            System.Text.StringBuilder builder = new System.Text.StringBuilder(64);
            for (int i = 0; i < _units.Count; i++)
            {
                Unit unit = _units[i];
                if (unit == null)
                {
                    continue;
                }

                builder.Append(unit.persistentID.ToString());
                builder.Append('|');
            }

            return builder.ToString();
        }

        private void RebuildRenderers()
        {
            _renderers.Clear();
            _rendererSet.Clear();
            _candidateRenderers.Clear();

            for (int i = 0; i < _units.Count; i++)
            {
                Unit unit = _units[i];
                if (unit == null)
                {
                    continue;
                }

                Renderer[] found = unit.GetComponentsInChildren<Renderer>(true);
                for (int j = 0; j < found.Length; j++)
                {
                    Renderer renderer = found[j];
                    if (renderer == null ||
                        !(renderer is MeshRenderer) &&
                        !(renderer is SkinnedMeshRenderer))
                    {
                        continue;
                    }

                    if (renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                    {
                        continue;
                    }

                    if (_rendererSet.Add(renderer))
                    {
                        _candidateRenderers.Add(renderer);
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

                // Draw the full airframe. The feed camera culling mask can
                // exclude wing/pylon layers even though they belong in the
                // thermal contour.
                _renderers.Add(renderer);
            }

            if (_renderers.Count == 0 && _candidateRenderers.Count > 0)
            {
                _renderers.AddRange(_candidateRenderers);
                if (!_cullingFallbackLogged && Warning != null)
                {
                    _cullingFallbackLogged = true;
                    Warning(
                        "Contour: no contour renderers were selected; " +
                        "drawing all " +
                        _candidateRenderers.Count +
                        " target renderers.");
                }
            }
        }

        private void EnsureTexture(RenderTexture feedTexture, float resolutionScale)
        {
            if (feedTexture == null)
            {
                ReleaseTexture();
                return;
            }

            float scale = Mathf.Clamp(resolutionScale, 0.25f, 1f);
            int width = Mathf.Max(1, Mathf.RoundToInt(feedTexture.width * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(feedTexture.height * scale));
            if (_texture != null &&
                _texture.width == width &&
                _texture.height == height)
            {
                return;
            }

            ReleaseTexture();
            _texture = new RenderTexture(width, height, 0, RenderTextureFormat.R8)
            {
                name = "PilotVisionTargetMask",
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
            if (_material == null)
            {
                return;
            }

            UnityEngine.Object.Destroy(_material);
            _material = null;
        }

        private static int CompareCandidates(Candidate a, Candidate b)
        {
            return a.Distance.CompareTo(b.Distance);
        }
    }
}
