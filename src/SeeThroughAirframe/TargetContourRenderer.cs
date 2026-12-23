using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeeThroughAirframe
{
    internal sealed class TargetContourRenderer
    {
        private const float CollectInterval = 0.1f;
        private const float RendererRefreshInterval = 5f;
        private const float HistoryClearGrace = 0.75f;
        private const int MaxInstancesPerBatch = 1023;

        private static readonly int InstancingVersionId =
            Shader.PropertyToID("_PilotVisionInstancingVersion");

        private sealed class Candidate
        {
            public Unit Unit;
            public float Distance;
        }

        private struct BatchKey : IEquatable<BatchKey>
        {
            public Mesh Mesh;
            public int Submesh;
            public int Pass;

            public bool Equals(BatchKey other)
            {
                return ReferenceEquals(Mesh, other.Mesh) &&
                       Submesh == other.Submesh &&
                       Pass == other.Pass;
            }

            public override bool Equals(object obj)
            {
                return obj is BatchKey && Equals((BatchKey)obj);
            }

            public override int GetHashCode()
            {
                int hash = ReferenceEquals(Mesh, null)
                    ? 0
                    : Mesh.GetHashCode();
                hash = (hash * 397) ^ Submesh;
                hash = (hash * 397) ^ Pass;
                return hash;
            }
        }

        private sealed class Batch
        {
            public readonly List<Matrix4x4> Matrices =
                new List<Matrix4x4>(64);
            public bool Active;
        }

        private readonly List<Unit> _units = new List<Unit>();
        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<int> _rendererSubmeshCounts = new List<int>();
        private readonly List<Mesh> _rendererMeshes = new List<Mesh>();
        private readonly List<bool> _rendererInstancedEligible =
            new List<bool>();
        private readonly List<Material> _materialScratch =
            new List<Material>(8);
        private readonly List<Candidate> _candidates = new List<Candidate>();
        private readonly HashSet<PersistentID> _candidateIds = new HashSet<PersistentID>();
        private readonly List<Unit> _contourHistory = new List<Unit>();
        private readonly HashSet<PersistentID> _contourHistoryIds = new HashSet<PersistentID>();
        private readonly HashSet<Renderer> _rendererSet = new HashSet<Renderer>();
        private readonly List<Renderer> _candidateRenderers = new List<Renderer>();
        private readonly CommandBuffer _commandBuffer = new CommandBuffer();
        private readonly List<uint> _signatureIds = new List<uint>(64);
        private readonly Dictionary<BatchKey, Batch> _batches =
            new Dictionary<BatchKey, Batch>();
        private readonly List<BatchKey> _activeBatchKeys =
            new List<BatchKey>();
        private readonly List<Batch> _batchPool = new List<Batch>();
        private readonly Matrix4x4[] _matrixScratch =
            new Matrix4x4[MaxInstancesPerBatch];

        private Shader _shader;
        private Material _material;
        private Material _instancedMaterial;
        private RenderTexture _texture;
        private Camera _camera;
        private Aircraft _historyAircraft;
        private Unit _selectedTarget;
        private bool _active;
        private bool _renderLogged;
        private bool _drawWarningLogged;
        private TargetContourScope _scope = TargetContourScope.Off;
        private bool _hasMaskViewProjection;
        private Matrix4x4 _maskViewProjection;
        private float _nextCollect;
        private float _nextRendererRefresh;
        private float _targetListEmptySince = -1f;
        private int _lastTargetListCount;
        private int _lastPartCount;
        private int _lastHierarchyRenderers;
        private int _lastSkippedLayer;
        private int _lastSkippedOtherUnit;
        private int _lastCappedRenderers;
        private string _lastDiagnosticSignature = string.Empty;
        private ulong _signature;
        private bool _instancingChecked;
        private bool _instancingSupported;
        private bool _maskDirty;
        private int _lastBatchCount;
        private int _lastDrawCommands;

        public Action<string> Log { get; set; }
        public Action<string> Warning { get; set; }

        public TargetContourRenderer()
        {
            _commandBuffer.name = "PilotVisionTargetMask";
        }

        public RenderTexture Texture => _texture;
        public int MaskPassCount =>
            _material != null ? _material.passCount : 0;
        public string SelectedTargetLabel =>
            _selectedTarget != null
                ? _selectedTarget.unitName + "#" +
                  _selectedTarget.persistentID
                : "none";
        public int LastTargetListCount => _lastTargetListCount;
        public int RendererCount => _renderers.Count;
        public int HistoryCount => _contourHistory.Count;
        public int LastBatchCount => _lastBatchCount;
        public int LastDrawCommands => _lastDrawCommands;
        public bool InstancingEnabled => _instancingSupported;
        public TargetContourScope Scope => _scope;
        public bool IsActive =>
            _active &&
            _texture != null &&
            _texture.IsCreated() &&
            _renderers.Count > 0;

        public void ResetState()
        {
            ClearMaskTexture();
            _active = false;
            _camera = null;
            _historyAircraft = null;
            _selectedTarget = null;
            _scope = TargetContourScope.Off;
            _signature = 0UL;
            _lastDiagnosticSignature = string.Empty;
            _nextCollect = 0f;
            _nextRendererRefresh = 0f;
            _targetListEmptySince = -1f;
            _lastTargetListCount = 0;
            _lastPartCount = 0;
            _lastHierarchyRenderers = 0;
            _lastSkippedLayer = 0;
            _lastSkippedOtherUnit = 0;
            _lastCappedRenderers = 0;
            _lastBatchCount = 0;
            _lastDrawCommands = 0;
            _units.Clear();
            _renderers.Clear();
            _rendererSubmeshCounts.Clear();
            _rendererMeshes.Clear();
            _rendererInstancedEligible.Clear();
            _materialScratch.Clear();
            _candidates.Clear();
            _candidateIds.Clear();
            _contourHistory.Clear();
            _contourHistoryIds.Clear();
            _candidateRenderers.Clear();
            _rendererSet.Clear();
            _signatureIds.Clear();
            ClearBatches();
        }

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
                _instancingChecked = false;
            }

            EnsureInstancingSupport();
        }

        private void EnsureInstancingSupport()
        {
            if (_instancingChecked ||
                _material == null ||
                _shader == null)
            {
                return;
            }

            _instancingChecked = true;
            bool platformSupported = SystemInfo.supportsInstancing;
            bool shaderSupported = _shader.isSupported;
            bool markerPresent =
                _material.HasProperty(InstancingVersionId);
            _instancingSupported =
                platformSupported && shaderSupported && markerPresent;
            if (_instancingSupported)
            {
                if (_instancedMaterial == null)
                {
                    _instancedMaterial = new Material(_shader)
                    {
                        name =
                            "PilotVisionTargetMaskInstancedMaterial",
                        hideFlags = HideFlags.DontSave
                    };
                    _instancedMaterial.enableInstancing = true;
                }
            }
            else if (Log != null)
            {
                Log(
                    "Contour: GPU instancing unavailable (" +
                    (!platformSupported
                        ? "platform"
                        : !shaderSupported
                            ? "shader unsupported"
                            : "old shader bundle") +
                    "); using per-renderer fallback.");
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
            Matrix4x4 maskViewProjection = default)
        {
            EnsureTexture(feedTexture, resolutionScale);
            _camera = flirCamera;

            _hasMaskViewProjection =
                maskViewProjection != default(Matrix4x4);
            if (_hasMaskViewProjection)
            {
                _maskViewProjection = maskViewProjection;
            }

            if (_scope != overlayScope)
            {
                _scope = overlayScope;
                ClearContourHistory();
                _units.Clear();
                _renderers.Clear();
                _rendererSubmeshCounts.Clear();
                _rendererMeshes.Clear();
                _rendererInstancedEligible.Clear();
                _candidateRenderers.Clear();
                _rendererSet.Clear();
                _signatureIds.Clear();
                ClearBatches();
                _signature = 0UL;
                _nextCollect = 0f;
                _nextRendererRefresh = 0f;
            }

            bool wanted =
                localAircraft != null &&
                flirCamera != null &&
                _material != null &&
                _texture != null &&
                overlayScope != TargetContourScope.Off;

            if (!wanted)
            {
                _active = false;
                ClearMaskTexture();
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
                    keepPreviousContours);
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
                " parts=" + _lastPartCount +
                " hierarchy=" + _lastHierarchyRenderers +
                " renderers=" + _renderers.Count +
                " skippedLayer=" + _lastSkippedLayer +
                " skippedUnit=" + _lastSkippedOtherUnit +
                " capped=" + _lastCappedRenderers +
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
                if (Log != null)
                {
                    Log("Contour: " + diagnostic);
                }
            }
        }

        public void SetActive(bool active)
        {
            _active = active;
            if (!active)
            {
                ClearMaskTexture();
            }
        }

        private void ClearMaskTexture()
        {
            if (_texture == null ||
                !_texture.IsCreated() ||
                !_maskDirty)
            {
                return;
            }

            RenderTexture previous = RenderTexture.active;
            try
            {
                _commandBuffer.Clear();
                _commandBuffer.SetRenderTarget(_texture);
                _commandBuffer.ClearRenderTarget(
                    true,
                    true,
                    Color.black,
                    MaskDepthPrefill.FarDepth);
                Graphics.ExecuteCommandBuffer(_commandBuffer);
                _maskDirty = false;
            }
            catch (Exception)
            {
            }
            finally
            {
                _commandBuffer.Clear();
                RenderTexture.active = previous;
            }
        }

        public void Render()
        {
            _lastBatchCount = 0;
            _lastDrawCommands = 0;
            if (!_active ||
                _camera == null ||
                _texture == null ||
                _material == null ||
                _renderers.Count == 0)
            {
                ClearMaskTexture();
                return;
            }

            Matrix4x4 maskViewProjection = _hasMaskViewProjection
                ? _maskViewProjection
                : GL.GetGPUProjectionMatrix(_camera.projectionMatrix, true) *
                  _camera.worldToCameraMatrix;
            Shader.SetGlobalMatrix(
                PilotVisionGlobals.TargetMaskVP,
                maskViewProjection);
            _material.SetMatrix(
                PilotVisionGlobals.TargetMaskVP,
                maskViewProjection);
            if (_instancedMaterial != null)
            {
                _instancedMaterial.SetMatrix(
                    PilotVisionGlobals.TargetMaskVP,
                    maskViewProjection);
            }

            _commandBuffer.Clear();
            _commandBuffer.SetRenderTarget(_texture);
            _commandBuffer.ClearRenderTarget(
                true,
                true,
                Color.black,
                MaskDepthPrefill.FarDepth);
            int drawn = 0;
            // Pass 0 writes a target-local depth buffer. Pass 1 fills only
            // fragments matching the nearest exterior surface, so internal
            // bays, nozzles, and gear cannot paint through the hull.
            // An older single-pass bundle is still accepted as a fill pass.
            int passCount = _material.passCount >= 2 ? 2 : 1;
            for (int pass = 0; pass < passCount; pass++)
            {
                _activeBatchKeys.Clear();
                bool countDrawn = pass == passCount - 1;
                for (int i = 0; i < _renderers.Count; i++)
                {
                    Renderer renderer = _renderers[i];
                    if (renderer == null ||
                        !renderer.enabled ||
                        !renderer.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    int submeshes = i < _rendererSubmeshCounts.Count
                        ? _rendererSubmeshCounts[i]
                        : 0;
                    if (submeshes <= 0)
                    {
                        continue;
                    }

                    if (countDrawn)
                    {
                        drawn++;
                    }

                    bool instanced = false;
                    if (_instancingSupported &&
                        _instancedMaterial != null &&
                        i < _rendererInstancedEligible.Count &&
                        _rendererInstancedEligible[i] &&
                        !renderer.forceRenderingOff)
                    {
                        Mesh mesh = i < _rendererMeshes.Count
                            ? _rendererMeshes[i]
                            : null;
                        if (mesh != null)
                        {
                            Matrix4x4 matrix = renderer.localToWorldMatrix;
                            for (int submesh = 0;
                                 submesh < submeshes;
                                 submesh++)
                            {
                                AppendBatch(
                                    new BatchKey
                                    {
                                        Mesh = mesh,
                                        Submesh = submesh,
                                        Pass = pass
                                    },
                                    matrix);
                            }

                            instanced = true;
                        }
                    }

                    if (!instanced)
                    {
                        for (int submesh = 0;
                             submesh < submeshes;
                             submesh++)
                        {
                            _commandBuffer.DrawRenderer(
                                renderer,
                                _material,
                                submesh,
                                pass);
                            _lastDrawCommands++;
                        }
                    }
                }

                FlushBatches();
            }

            if (drawn > 0)
            {
                Vector4 maskSize = new Vector4(
                    1f / Mathf.Max(1, _texture.width),
                    1f / Mathf.Max(1, _texture.height),
                    _texture.width,
                    _texture.height);
                Shader.SetGlobalVector(
                    PilotVisionGlobals.MaskSize,
                    maskSize);
                Shader.SetGlobalVector(
                    PilotVisionGlobals.TargetMaskSize,
                    maskSize);
                RenderTexture previous = RenderTexture.active;
                try
                {
                    Graphics.ExecuteCommandBuffer(_commandBuffer);
                    _maskDirty = true;
                }
                catch (Exception)
                {
                    _active = false;
                    _maskDirty = true;
                    _commandBuffer.Clear();
                    RenderTexture.active = previous;
                    return;
                }
                RenderTexture.active = previous;
                if (!_renderLogged)
                {
                    _renderLogged = true;
                    if (Log != null)
                    {
                        Log(
                            "Contour mask rendered: renderers=" + drawn +
                            " batches=" + _lastBatchCount +
                            " draws=" + _lastDrawCommands +
                            " instancing=" + _instancingSupported +
                            " size=" + _texture.width + "x" + _texture.height);
                    }
                }
            }
            else
            {
                // Execute the color clear even when nothing was drawn,
                // otherwise the feed keeps sampling the previous mask.
                RenderTexture previous = RenderTexture.active;
                Graphics.ExecuteCommandBuffer(_commandBuffer);
                RenderTexture.active = previous;
                _commandBuffer.Clear();
                _maskDirty = false;
                _active = false;
                if (!_drawWarningLogged)
                {
                    _drawWarningLogged = true;
                    if (Warning != null)
                    {
                        Warning("Contour mask: no renderers were drawn.");
                    }
                }
            }
        }

        public void Dispose()
        {
            ReleaseTexture();
            DisposeMaterial();
            _units.Clear();
            _renderers.Clear();
            _rendererSubmeshCounts.Clear();
            _rendererMeshes.Clear();
            _rendererInstancedEligible.Clear();
            _materialScratch.Clear();
            _candidates.Clear();
            _candidateIds.Clear();
            _contourHistory.Clear();
            _contourHistoryIds.Clear();
            _candidateRenderers.Clear();
            _rendererSet.Clear();
            _signatureIds.Clear();
            ClearBatches();
            _shader = null;
            _camera = null;
            _historyAircraft = null;
            _active = false;
            _lastBatchCount = 0;
            _lastDrawCommands = 0;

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
            bool keepPreviousContours)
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
            _selectedTarget = targets != null && targets.Count > 0
                ? targets[0]
                : null;

            bool selectedOnly =
                overlayScope == TargetContourScope.SelectedTarget;
            bool useTargetList =
                overlayScope == TargetContourScope.TargetList ||
                overlayScope == TargetContourScope.AllKnown;
            bool useTracking =
                overlayScope == TargetContourScope.AllKnown;

            UpdateContourHistory(
                targets,
                localAircraft,
                maxContourTargets,
                keepPreviousContours,
                selectedOnly);

            if (selectedOnly)
            {
                if (_selectedTarget != null)
                {
                    AddUnit(
                        _selectedTarget,
                        localAircraft,
                        flirCamera,
                        enemiesOnly,
                        maxRange,
                        true);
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

            // An explicitly selected target must survive range/team filters
            // and the distance cap. Keep it out of history in Selected mode.
            if (!selectedOnly && _selectedTarget != null)
            {
                AddUnit(
                    _selectedTarget,
                    localAircraft,
                    flirCamera,
                    enemiesOnly,
                    maxRange,
                    true);
            }

            if (keepPreviousContours &&
                !selectedOnly &&
                overlayScope != TargetContourScope.Off)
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
            if (_selectedTarget != null)
            {
                for (int i = 0; i < _candidates.Count; i++)
                {
                    if (_candidates[i].Unit == _selectedTarget)
                    {
                        _units.Add(_candidates[i].Unit);
                        break;
                    }
                }
            }

            for (int i = 0; i < _candidates.Count && _units.Count < limit; i++)
            {
                if (_candidates[i].Unit == _selectedTarget)
                {
                    continue;
                }

                _units.Add(_candidates[i].Unit);
            }

            ulong signature = BuildSignature();
            if (signature != _signature)
            {
                _signature = signature;
                RebuildRenderers();
                _nextRendererRefresh =
                    Time.unscaledTime + RendererRefreshInterval;
            }
        }

        private void UpdateContourHistory(
            List<Unit> targets,
            Aircraft localAircraft,
            int maxContourTargets,
            bool keepPreviousContours,
            bool selectedOnly)
        {
            if (selectedOnly)
            {
                // SelectedTarget means exactly one target, never a
                // target-list history group.
                ClearContourHistory();
                return;
            }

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
            float maxRange,
            bool force = false)
        {
            if (unit == null ||
                unit == localAircraft ||
                unit.disabled ||
                unit.transform == null)
            {
                return;
            }

            if (!force &&
                enemiesOnly &&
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
            if (!force && distance > maxRange)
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

        private ulong BuildSignature()
        {
            // Sort persistent IDs so a distance reorder does not change the
            // membership hash. 64-bit FNV-1a over the ID set.
            _signatureIds.Clear();
            for (int i = 0; i < _units.Count; i++)
            {
                Unit unit = _units[i];
                if (unit != null)
                {
                    _signatureIds.Add(unit.persistentID.Id);
                }
            }

            if (_signatureIds.Count == 0)
            {
                return 0UL;
            }

            _signatureIds.Sort();
            ulong hash = 14695981039346656037UL;
            hash ^= (ulong)_signatureIds.Count;
            hash *= 1099511628211UL;
            for (int i = 0; i < _signatureIds.Count; i++)
            {
                hash ^= _signatureIds[i];
                hash *= 1099511628211UL;
            }

            return hash == 0UL ? 1UL : hash;
        }

        private void RebuildRenderers()
        {
            _renderers.Clear();
            _rendererSubmeshCounts.Clear();
            _rendererMeshes.Clear();
            _rendererInstancedEligible.Clear();
            _rendererSet.Clear();
            _candidateRenderers.Clear();
            ClearBatches();
            _lastPartCount = 0;
            _lastHierarchyRenderers = 0;
            _lastSkippedLayer = 0;
            _lastSkippedOtherUnit = 0;
            _lastCappedRenderers = 0;

            for (int i = 0; i < _units.Count; i++)
            {
                Unit unit = _units[i];
                if (unit == null)
                {
                    continue;
                }

                int remaining = 2048 - _renderers.Count;
                if (remaining <= 0)
                {
                    _lastCappedRenderers++;
                    break;
                }

                UnitMeshStats stats;
                UnitMeshCollector.CollectAndAppend(
                    unit,
                    _renderers,
                    _rendererSet,
                    null,
                    -1,
                    Mathf.Min(512, remaining),
                    _camera != null ? _camera.cullingMask : 0,
                    out stats,
                    true);

                _lastPartCount += stats.PartCount;
                _lastHierarchyRenderers += stats.HierarchyRenderers;
                _lastSkippedLayer += stats.SkippedLayer;
                _lastSkippedOtherUnit += stats.SkippedOtherUnit;
                _lastCappedRenderers += stats.Capped;
            }

            // Cache submesh counts and the static-mesh instancing inputs so
            // the draw loops never allocate a sharedMaterials array.
            int write = 0;
            for (int read = 0; read < _renderers.Count; read++)
            {
                Renderer renderer = _renderers[read];
                if (renderer == null)
                {
                    continue;
                }

                _materialScratch.Clear();
                renderer.GetSharedMaterials(_materialScratch);
                int submeshes = _materialScratch.Count;
                if (submeshes <= 0)
                {
                    continue;
                }

                Mesh mesh = null;
                bool instancedEligible = false;
                if (renderer is MeshRenderer &&
                    !renderer.isPartOfStaticBatch)
                {
                    MeshFilter filter = renderer.GetComponent<MeshFilter>();
                    if (filter != null)
                    {
                        mesh = filter.sharedMesh;
                        instancedEligible =
                            mesh != null &&
                            submeshes <= mesh.subMeshCount;
                    }
                }

                if (write != read)
                {
                    _renderers[write] = renderer;
                }

                _rendererSubmeshCounts.Add(submeshes);
                _rendererMeshes.Add(mesh);
                _rendererInstancedEligible.Add(instancedEligible);
                write++;
            }

            if (write < _renderers.Count)
            {
                _renderers.RemoveRange(
                    write,
                    _renderers.Count - write);
            }
        }

        private void ClearBatches()
        {
            _activeBatchKeys.Clear();
            foreach (Batch batch in _batches.Values)
            {
                batch.Active = false;
                batch.Matrices.Clear();
                _batchPool.Add(batch);
            }

            _batches.Clear();
        }

        private void AppendBatch(BatchKey key, Matrix4x4 matrix)
        {
            Batch batch;
            if (!_batches.TryGetValue(key, out batch))
            {
                int poolCount = _batchPool.Count;
                if (poolCount > 0)
                {
                    batch = _batchPool[poolCount - 1];
                    _batchPool.RemoveAt(poolCount - 1);
                }
                else
                {
                    batch = new Batch();
                }

                _batches.Add(key, batch);
            }

            if (!batch.Active)
            {
                batch.Active = true;
                batch.Matrices.Clear();
                _activeBatchKeys.Add(key);
            }

            batch.Matrices.Add(matrix);
            if (batch.Matrices.Count >= MaxInstancesPerBatch)
            {
                DrawBatch(key, batch);
                batch.Matrices.Clear();
            }
        }

        private void FlushBatches()
        {
            for (int i = 0; i < _activeBatchKeys.Count; i++)
            {
                BatchKey key = _activeBatchKeys[i];
                Batch batch;
                if (_batches.TryGetValue(key, out batch))
                {
                    DrawBatch(key, batch);
                    batch.Matrices.Clear();
                    batch.Active = false;
                }
            }

            _activeBatchKeys.Clear();
        }

        private void DrawBatch(BatchKey key, Batch batch)
        {
            int count = batch.Matrices.Count;
            if (count <= 0 ||
                key.Mesh == null ||
                _instancedMaterial == null)
            {
                return;
            }

            batch.Matrices.CopyTo(_matrixScratch);
            _commandBuffer.DrawMeshInstanced(
                key.Mesh,
                key.Submesh,
                _instancedMaterial,
                key.Pass,
                _matrixScratch,
                count);
            _lastBatchCount++;
            _lastDrawCommands++;
        }

        private void EnsureTexture(RenderTexture feedTexture, float resolutionScale)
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
                _texture.IsCreated() &&
                _texture.width == width &&
                _texture.height == height)
            {
                return;
            }

            ReleaseTexture();
            _texture =
                CreateMaskTexture(
                    width,
                    height,
                    RenderTextureFormat.R8) ??
                CreateMaskTexture(
                    width,
                    height,
                    RenderTextureFormat.ARGB32);
            _maskDirty = true;
            ClearMaskTexture();
        }

        private static RenderTexture CreateMaskTexture(
            int width,
            int height,
            RenderTextureFormat format)
        {
            RenderTexture texture = new RenderTexture(
                width,
                height,
                24,
                format,
                RenderTextureReadWrite.Linear)
            {
                name = "PilotVisionTargetMask",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };

            if (texture.Create() && texture.IsCreated())
            {
                return texture;
            }

            texture.Release();
            UnityEngine.Object.Destroy(texture);
            return null;
        }

        private void ReleaseTexture()
        {
            _maskDirty = false;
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
            _instancingChecked = false;
            _instancingSupported = false;
            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
                _material = null;
            }

            if (_instancedMaterial != null)
            {
                UnityEngine.Object.Destroy(_instancedMaterial);
                _instancedMaterial = null;
            }

        }

        private static int CompareCandidates(Candidate a, Candidate b)
        {
            return a.Distance.CompareTo(b.Distance);
        }
    }
}
